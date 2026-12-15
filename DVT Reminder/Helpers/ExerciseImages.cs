using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using DVTReminder.Models;

namespace DVTReminder.Helpers;

/// <summary>
/// Chooses the picture for an exercise when it is shown (issue 28).  Built-in exercises store the male picture's pack
/// URI; with the female figure chosen, the picture of the same name in Images/female is shown instead, when there is
/// one.  Stored paths never change, and pictures the user chose for their own exercises are returned as they are.
/// </summary>
public static class ExerciseImages
{
    private const string BuiltInPrefix = "pack://application:,,,/Images/";
    private const string FemaleFolder = "female/";

    private static readonly Lazy<HashSet<string>> Resources = new(ReadResourceNames);

    /// <summary>The path to show for an exercise's picture with the chosen figure.</summary>
    public static string? Resolve(string? imagePath, ExerciseFigure figure)
    {
        if (figure != ExerciseFigure.Female || imagePath == null
            || !imagePath.StartsWith(BuiltInPrefix, StringComparison.OrdinalIgnoreCase))
            return imagePath;

        var name = imagePath.Substring(BuiltInPrefix.Length);
        if (name.Contains('/'))
            return imagePath;

        var female = "images/" + FemaleFolder + name.ToLowerInvariant();
        return Resources.Value.Contains(female) ? BuiltInPrefix + FemaleFolder + name : imagePath;
    }

    /// <summary>How long a picture from a file may take to load before it is given up (issue 16).</summary>
    public static readonly TimeSpan FileLoadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Loads a built-in picture from its pack URI.  These are in the app, so it is quick.</summary>
    public static BitmapImage LoadResource(string packUri)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.UriSource = new Uri(packUri, UriKind.Absolute);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        return bitmap;
    }

    /// <summary>
    /// Loads a picture the user chose from a file, off the UI thread, so a slow or unavailable network drive can't
    /// block the app (issue 16).  Returns null, and logs why, when the file is missing or takes longer than
    /// <see cref="FileLoadTimeout"/>; throws when the file can't be read as a picture.
    /// </summary>
    public static async Task<BitmapSource?> LoadFileAsync(string path)
    {
        var load = Task.Run(() =>
        {
            if (!File.Exists(path))
                return null;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze(); // So the UI thread can use it
            return (BitmapSource?)bitmap;
        });

        if (await Task.WhenAny(load, Task.Delay(FileLoadTimeout)) != load)
        {
            Log.Warning($"The picture {path} took longer than {FileLoadTimeout.TotalSeconds:0} seconds to load, so it isn't shown");
            // Observe a later failure, so it isn't reported as unobserved
            _ = load.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            return null;
        }

        var result = await load;
        if (result == null)
            Log.Warning($"The picture {path} wasn't found, so it isn't shown");
        return result;
    }

    // The names of the WPF resources built into the app, lower case, as "images/female/knee_lifts.png".
    private static HashSet<string> ReadResourceNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream(assembly.GetName().Name + ".g.resources");
            if (stream == null)
                return names;

            using var reader = new ResourceReader(stream);
            foreach (var key in reader.Cast<System.Collections.DictionaryEntry>().Select(e => (string)e.Key))
                names.Add(key);
        }
        catch (Exception ex)
        {
            Log.Warning("Couldn't list the built-in pictures; the male pictures are shown", ex);
        }

        return names;
    }
}
