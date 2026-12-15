using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using DVTReminder.Models;

namespace DVTReminder.Helpers;

/// <summary>What went wrong the last time settings were loaded.</summary>
public enum SettingsLoadProblem
{
    None,

    /// <summary>The file couldn't be read (locked or denied).  Defaults are used in memory and the file is never saved over.</summary>
    Unreadable,

    /// <summary>The file wasn't valid settings.  It was renamed to <see cref="SettingsManager.CorruptBackupPath"/> and the defaults saved.</summary>
    Corrupt
}

public static class SettingsManager
{
    private const string FileName = "settings.json";
    private const int Retries = 3;
    private const int RetryDelayMilliseconds = 100;

    private static readonly string ConfigFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DVTReminder");

    // Folders whose settings file couldn't be read.  Saving there is refused, so defaults never overwrite a file
    // that is only locked (issue 14).  A later successful read lifts it.
    private static readonly HashSet<string> SaveBlocked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>What went wrong the last time settings were loaded.</summary>
    public static SettingsLoadProblem LastLoadProblem { get; private set; }

    /// <summary>Where a corrupt settings file was moved to, when <see cref="LastLoadProblem"/> is Corrupt.</summary>
    public static string? CorruptBackupPath { get; private set; }

    public static AppSettings Load() => Load(ConfigFolder);

    /// <summary>Saves the settings; returns false, and leaves the old file whole, when they couldn't be written.</summary>
    public static bool Save(AppSettings settings) => Save(settings, ConfigFolder);

    /// <summary>
    /// Loads the settings from a folder.  Never throws: a locked or unreadable file gives defaults in memory and
    /// blocks saving there; a corrupt file is kept as a backup and replaced with the defaults.
    /// </summary>
    public static AppSettings Load(string folder)
    {
        LastLoadProblem = SettingsLoadProblem.None;
        CorruptBackupPath = null;

        var file = Path.Combine(folder, FileName);
        if (!File.Exists(file))
            return CreateDefaultSettings(folder);

        string json;
        try
        {
            json = WithRetry(() => File.ReadAllText(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Unreadable(folder, ex);
        }

        AppSettings? settings = null;
        JsonException? parseError = null;
        try
        {
            settings = JsonSerializer.Deserialize<AppSettings>(json);
        }
        catch (JsonException ex)
        {
            parseError = ex;
        }

        if (settings == null)
        {
            // Bad JSON, an empty file or a bare null: keep it beside the new file, then start again.
            var backup = Path.Combine(folder, $"settings.corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            try
            {
                WithRetry(() => { File.Move(file, backup); return true; });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // It can't be moved aside, so it mustn't be saved over either.
                return Unreadable(folder, ex);
            }

            Log.Warning($"The settings file wasn't valid; it was kept as {backup} and the defaults were saved", parseError);
            SaveBlocked.Remove(folder);
            LastLoadProblem = SettingsLoadProblem.Corrupt;
            CorruptBackupPath = backup;
            return CreateDefaultSettings(folder);
        }

        SaveBlocked.Remove(folder);

        // Correct out-of-range intervals and missing lists in memory; the corrections are written at the next save.
        settings.Normalise();
        AddNewDefaultExercises(settings);
        return settings;
    }

    /// <summary>
    /// Saves the settings to a folder: written to a temporary file, then moved over the old one in one step, so a
    /// write cut short never leaves a partial file.  Never throws; returns false when they couldn't be written.
    /// </summary>
    public static bool Save(AppSettings settings, string folder)
    {
        if (SaveBlocked.Contains(folder))
            return false;

        var file = Path.Combine(folder, FileName);
        var temp = file + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            var bytes = Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));

            WithRetry(() =>
            {
                using var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(flushToDisk: true);
                return true;
            });
            WithRetry(() => { File.Move(temp, file, overwrite: true); return true; });
            return true;
        }
        catch (Exception ex)
        {
            Log.Warning($"Couldn't save the settings to {file}", ex);
            try { File.Delete(temp); } catch (Exception) { }
            return false;
        }
    }

    private static AppSettings Unreadable(string folder, Exception exception)
    {
        Log.Warning($"Couldn't read the settings in {folder}; using the defaults without saving them", exception);
        SaveBlocked.Add(folder);
        LastLoadProblem = SettingsLoadProblem.Unreadable;
        return new AppSettings { Exercises = GetDefaultExercises() };
    }

    /// <summary>Runs a file operation, trying again a few times on a sharing violation or a denied access.</summary>
    private static T WithRetry<T>(Func<T> action)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException)
                                       && ex is not FileNotFoundException and not DirectoryNotFoundException
                                       && attempt < Retries)
            {
                Thread.Sleep(RetryDelayMilliseconds);
            }
        }
    }

    /// <summary>
    /// Returns the list of built-in default exercises.
    /// </summary>
    public static List<Exercise> GetDefaultExercises()
    {
        return new List<Exercise>
        {
            new Exercise
            {
                Name = "Ankle Circles",
                Description = "Rotate each ankle 10 times clockwise, then 10 times anti-clockwise. Repeat 3 times. This promotes blood flow in the lower legs. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/ankle_circles.png"
            },
            new Exercise
            {
                Name = "Calf Raises",
                Description = "Stand and rise onto your toes 10 times, hold each lift for for 2 seconds, then lower. Repeat 3 times. Use a chair for balance if needed. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/calf_raises.png"
            },
            new Exercise
            {
                Name = "Arm Circles and Shoulder Rolls",
                Description = "Extend your arms slightly out to the sides and make slow circles forwards and backwards. Follow with gentle shoulder rolls. Do 10 to 15 repetitions each direction. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/arm_rolls.png"
            },
            new Exercise
            {
                Name = "Knee Lifts",
                Description = "While seated or standing, lift each knee towards your chest alternately. Do 10 lifts per leg. Repeat 3 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/knee_lifts.png"
            },
            new Exercise
            {
                Name = "Seated Torso Twists",
                Description = "Sit upright with feet flat on the floor. Gently rotate your upper body to the left, then to the right. Perform 10 to 15 twists each side. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/seated_torso_twists.png"
            },
            new Exercise
            {
                Name = "Walk Around",
                Description = "Take a short walk around the room or house for 2-3 minutes. Walk up and down the stairs. Get the blood flowing! Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/walk_around.png"
            },
            new Exercise
            {
                Name = "Neck Side Tilts",
                Description = "Sit or stand upright with shoulders relaxed. Slowly tilt your head towards one shoulder, keeping your face forward. Return to centre, then tilt towards the opposite shoulder. Move gently and without forcing the stretch. Perform 5 to 10 tilts on each side. Repeat 2 to 3 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/neck_side_tilts.png"
            },
            new Exercise
            {
                Name = "Leg Extensions",
                Description = "While seated, extend each leg straight out and hold for 5 seconds. Lower slowly. Repeat 10 times per leg, and 3 times in total. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/leg_extensions.png"
            },
            new Exercise
            {
                Name = "Heel-Toe Rocks",
                Description = "While standing, rock from heels to toes 15 times. This activates the calf muscle pump. Repeat 3 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/heel_toe_rocks.png"
            },
            new Exercise
            {
                Name = "Standing Hip Openers",
                Description = "Stand tall and gently move one leg outward in a small arc, then bring it back to centre. Keep your upper body still and movements controlled. Do 10 repetitions per leg. Repeat 3 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/standing_hip_openers.png"
            },
            new Exercise
            {
                Name = "Seated Foot Pumps",
                Description = "While seated, keep your heels on the floor and lift your toes up, then reverse by keeping toes down and lifting heels. Perform 20 to 30 pumps, repeat 3 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/seated_foot_pumps.png"
            },
            new Exercise
            {
                Name = "Marching on the Spot",
                Description = "Stand upright and alternately lift your knees as if marching. Swing your arms naturally. Do this for 1 to 2 minutes. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/marching_on_spot.png"
            },

            // Added in 1.4.1 (issue 24); existing settings get these once, through AddNewDefaultExercises
            new Exercise
            {
                Name = "Seated Ankle Pumps and Circles",
                Description = "While seated, point your toes up towards you, then down, 15 times. Then lift one foot slightly and circle the ankle 10 times each way, and change feet. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/seated_ankle_pumps_circles.png"
            },
            new Exercise
            {
                Name = "Seated Chest Openers",
                Description = "Sit upright away from the back of the chair. Clasp your hands behind you and gently squeeze your shoulder blades together for 5 seconds, then open your arms wide to the sides and hold for 5 seconds. Repeat 5 times. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/seated_chest_openers.png"
            },
            new Exercise
            {
                Name = "Seated Shoulder Rolls and Neck Stretch",
                Description = "Sit upright and roll your shoulders backwards 10 times. Then place one hand on your head and gently tilt your head towards that shoulder. Hold for 15 seconds, then change sides. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/seated_shoulder_rolls_stretch.png"
            },
            new Exercise
            {
                Name = "Standing Calf Raises and Stretch",
                Description = "Hold the back of a chair and rise onto your toes 15 times. Then step one foot back, keep that heel on the floor and lean forward gently until you feel the stretch in the calf. Hold for 20 seconds on each leg. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/standing_calf_raise_stretch.png"
            },
            new Exercise
            {
                Name = "Wrist and Forearm Stretch",
                Description = "Hold one arm out in front, palm down. With the other hand, gently bend the wrist up and hold for 15 seconds, then bend it down and hold for 15 seconds. Change arms. Have a drink of water!",
                ImagePath = "pack://application:,,,/Images/wrist_forearm_tension.png"
            }
        };
    }

    /// <summary>The version of the built-in exercise list.  2 added five exercises in 1.4.1 (issue 24).</summary>
    public const int CurrentDefaultExercisesVersion = 2;

    // The exercises each version of the list added, by name
    private static readonly string[] AddedInVersion2 =
    {
        "Seated Ankle Pumps and Circles",
        "Seated Chest Openers",
        "Seated Shoulder Rolls and Neck Stretch",
        "Standing Calf Raises and Stretch",
        "Wrist and Forearm Stretch"
    };

    /// <summary>
    /// Adds the built-in exercises that are newer than the settings' list, once: the version is then recorded, so
    /// an exercise the user deletes afterwards stays deleted.  An exercise with the same name isn't added twice.
    /// Returns true when the settings changed; they are written at the next save.
    /// </summary>
    public static bool AddNewDefaultExercises(AppSettings settings)
    {
        if (settings.DefaultExercisesVersion >= CurrentDefaultExercisesVersion)
            return false;

        var defaults = GetDefaultExercises();
        foreach (var name in AddedInVersion2)
        {
            if (!settings.Exercises.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)))
                settings.Exercises.Add(defaults.First(d => d.Name == name));
        }

        settings.DefaultExercisesVersion = CurrentDefaultExercisesVersion;
        return true;
    }

    private static AppSettings CreateDefaultSettings(string folder)
    {
        var settings = new AppSettings
        {
            Exercises = GetDefaultExercises(),
            DefaultExercisesVersion = CurrentDefaultExercisesVersion
        };

        // There is no file to protect now, so saving is allowed again.  A failed save is ignored: the next one
        // writes the same settings.
        SaveBlocked.Remove(folder);
        Save(settings, folder);
        return settings;
    }
}