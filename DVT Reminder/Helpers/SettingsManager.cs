using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using DVTReminder.Models;

namespace DVTReminder.Helpers;

public static class SettingsManager
{
    private static readonly string ConfigFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DVTReminder");

    private static readonly string ConfigFile = Path.Combine(ConfigFolder, "settings.json");

    public static AppSettings Load()
    {
        if (!File.Exists(ConfigFile))
            return CreateDefaultSettings();

        try
        {
            var json = File.ReadAllText(ConfigFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json);
            if (settings == null)
                return CreateDefaultSettings();

            // Correct out-of-range intervals in memory; the corrected values are written at the next save.
            settings.Normalise();
            return settings;
        }
        catch
        {
            return CreateDefaultSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(ConfigFolder);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ConfigFile, json);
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
            }
        };
    }

    private static AppSettings CreateDefaultSettings()
    {
        var settings = new AppSettings
        {
            Exercises = GetDefaultExercises()
        };

        Save(settings);
        return settings;
    }
}