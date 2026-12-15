using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DVTReminder.Helpers;
using DVTReminder.Models;

namespace DVTReminder.Updates;

/// <summary>The values from the multifariousUpdates plugin's product "DVT Reminder".</summary>
public static class UpdateConfig
{
    public const string Endpoint = "https://multifarious.filkin.com/wp-json/multifarious-updates/v1/products/dvt-reminder/latest";

    /// <summary>Exactly the slug in the plugin: it is part of the signed message, so a mismatch makes every signature fail.</summary>
    public const string ProductSlug = "dvt-reminder";

    /// <summary>The name in the user agent, the temporary folder and the installer's file name.</summary>
    public const string ProductName = "DVTReminder";

    /// <summary>
    /// Public keys by key id (ECDSA P-256, PEM).  A new key ships here before the plugin switches to it (key rotation).
    /// A release signed with a key not listed here is refused, and nothing is installed.  dvt-2026-1 was made in
    /// multifariousRelease on 15 December 2026; its private key is on the publisher's computer only and is never
    /// committed or uploaded.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> PublicKeys = new Dictionary<string, string>
    {
        ["dvt-2026-1"] =
            "-----BEGIN PUBLIC KEY-----\n" +
            "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEu7k8LV09Cyh2IFhSF5hlbsK3Kg8c\n" +
            "RP1qrebXWPdD3BTV53d70e2tza09+3u5CwhD++VtwtRV+NVLrkRaM8ngQA==\n" +
            "-----END PUBLIC KEY-----",
    };
}

/// <summary>
/// Software updates from multifarious.filkin.com (the multifariousUpdates plugin), for the tray app: checking,
/// remembering what was found, describing a failure and starting the installer (issue 11, TDD 7.11).  UpdateClient
/// does the asking, downloading and verifying; nothing is installed unless size, SHA-256 and the ECDSA signature all
/// match.  MainWindow decides when to check and what to show.
/// </summary>
public static class UpdateService
{
    /// <summary>How long after a check the next automatic one is made.</summary>
    public static readonly TimeSpan CheckEvery = TimeSpan.FromHours(24);

    /// <summary>How long after a failed automatic check it is tried again.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromHours(1);

    /// <summary>How long after start-up the first automatic check is made, so it doesn't run while Windows signs in.</summary>
    public static readonly TimeSpan FirstCheckAfter = TimeSpan.FromMinutes(1);

    private static UpdateClient? _client;

    public static UpdateClient Client => _client ??= new UpdateClient(UpdateConfig.Endpoint, UpdateConfig.ProductSlug,
        UpdateConfig.PublicKeys, SemanticVersion.Current, UpdateConfig.ProductName);

    /// <summary>Where installers are downloaded; emptied at the next start (a running installer can't delete itself).</summary>
    public static string TempFolder => Path.Combine(Path.GetTempPath(), UpdateConfig.ProductName, "Updates");

    /// <summary>The installer's file name before its version.</summary>
    public const string InstallerStem = "DVTReminderSetup";

    /// <summary>Asks for the newest stable release.  Never throws: a failure comes back as UpdateOutcome.Failed.</summary>
    public static Task<UpdateCheckResult> CheckAsync() => Client.CheckAsync("stable");

    /// <summary>
    /// Keeps a check's answer: when it ran, and the newer version or none.  A failed check changes nothing, so a
    /// version found earlier is still offered.
    /// </summary>
    public static void Record(UpdateSettings updates, UpdateCheckResult result, DateTime nowUtc)
    {
        if (result.Outcome == UpdateOutcome.Failed)
            return;

        updates.LastCheckUtc = nowUtc;
        updates.AvailableVersion = result.Outcome is UpdateOutcome.Available or UpdateOutcome.Required
            ? result.Info!.Version
            : string.Empty;
    }

    /// <summary>The version found earlier when it is still newer than this one, else null (it has been installed).</summary>
    public static string? NewerVersion(UpdateSettings updates, SemanticVersion current) =>
        SemanticVersion.TryParse(updates.AvailableVersion, out var found) && found! > current
            ? updates.AvailableVersion
            : null;

    /// <summary>A failure as a sentence for the user.</summary>
    public static string Describe(UpdateFailure? failure)
    {
        if (failure is null)
            return string.Empty;

        var v = failure.Values.Select(Format).ToArray();
        string Value(int i) => i < v.Length ? v[i] : string.Empty;

        return failure.Problem switch
        {
            UpdateProblem.InvalidVersion => "The update server gave a version number that isn't valid.",
            UpdateProblem.NoAnswer => "The update server didn't answer in time.",
            UpdateProblem.Connection => $"DVT Reminder couldn't connect to the update server: {Value(0)}",
            UpdateProblem.ServerStatus => $"The update server answered with an error ({Value(0)} {Value(1)}).".Replace(" )", ")"),
            UpdateProblem.Incomplete => "The update server's answer was incomplete.",
            UpdateProblem.OtherProduct => $"The update server described another product ({Value(0)}).",
            UpdateProblem.DownloadNotOnServer => "The download isn't on the update server.",
            UpdateProblem.DownloadStatus => $"The download failed ({Value(0)} {Value(1)}).".Replace(" )", ")"),
            UpdateProblem.SizeWrong => $"The download is the wrong size: {Value(0)} bytes expected, {Value(1)} received.",
            UpdateProblem.SizeTooLong => $"The download is larger than the {Value(0)} bytes expected.",
            UpdateProblem.FileMissing => "The downloaded file is missing.",
            UpdateProblem.HashMismatch => "The downloaded file doesn't match the release.",
            UpdateProblem.UnknownKey => $"The release is signed with a key this version doesn't know ({Value(0)}).",
            UpdateProblem.SignatureNotBase64 => "The release's signature can't be read.",
            UpdateProblem.SignatureBad => "The release's signature doesn't match.",
            UpdateProblem.SignatureUnchecked => $"The release's signature couldn't be checked: {Value(0)}",
            _ => failure.ToString(),
        };
    }

    // Byte counts with digit grouping; anything else as it is.
    private static string Format(object value) =>
        value is long n ? n.ToString("N0", CultureInfo.CurrentCulture) : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>
    /// Release notes as plain text.  The notes are the changelog's Markdown, and the update window shows plain text:
    /// heading marks and bold marks are taken out, and list items keep their hyphen.
    /// </summary>
    public static string PlainNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
            return string.Empty;

        var lines = notes.Replace("\r\n", "\n").Trim().Split('\n')
            .Select(line => line.TrimStart().StartsWith('#') ? line.TrimStart().TrimStart('#').Trim() : line.TrimEnd())
            .Select(line => line.Replace("**", string.Empty).Replace("__", string.Empty));
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Starts the verified installer silently.  Setup sets the app's exit event, waits for it to close, installs and
    /// starts the new version (TDD 9.3).  False when it couldn't be started.
    /// </summary>
    public static bool StartInstaller(string path)
    {
        try
        {
            Log.Info("Starting the update installer " + Path.GetFileName(path));
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART",
                UseShellExecute = true,
            });
            return true;
        }
        catch (Win32Exception ex)
        {
            Log.Warning("The update installer couldn't be started", ex);
            return false;
        }
    }

    /// <summary>Deletes installers from earlier updates.</summary>
    public static void CleanTempFolder()
    {
        try
        {
            if (Directory.Exists(TempFolder))
                foreach (var file in Directory.EnumerateFiles(TempFolder))
                    File.Delete(file);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
