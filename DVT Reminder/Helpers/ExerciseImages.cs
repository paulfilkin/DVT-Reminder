using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Resources;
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
