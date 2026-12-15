using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace DVTReminder.Helpers;

/// <summary>
/// A small log for diagnosing problems on a user's machine (issue 12).  One file a day in
/// %LocalAppData%\DVTReminder\logs, files older than <see cref="KeepDays"/> days deleted, each day's file capped at
/// <see cref="MaxFileBytes"/>.  User names in paths are replaced, so the log can be sent for support.  Never throws.
/// </summary>
public static class Log
{
    public const int KeepDays = 14;
    public const long MaxFileBytes = 1024 * 1024;

    /// <summary>The folder the app's log is written to.</summary>
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DVTReminder", "logs");

    private static readonly object Sync = new();
    private static readonly HashSet<string> Tidied = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> Capped = new(StringComparer.OrdinalIgnoreCase);

    // C:\Users\<name>\... in any message or stack trace
    private static readonly Regex UserPath = new(@"(?i)\b([a-z]:\\users\\)[^\\\s""']+", RegexOptions.Compiled);

    public static void Info(string message) => Write("INFO", message, null, Folder);

    public static void Warning(string message, Exception? exception = null) => Write("WARNING", message, exception, Folder);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception, Folder);

    /// <summary>Writes one entry to the log in a folder.  Public for testing; the app uses Info, Warning and Error.</summary>
    public static void Write(string level, string message, Exception? exception, string folder)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(folder);
                if (Tidied.Add(folder))
                    DeleteOldFiles(folder);

                var file = Path.Combine(folder, $"DVTReminder-{DateTime.Now:yyyyMMdd}.log");
                if (Capped.Contains(file))
                    return;

                var entry = new StringBuilder()
                    .Append($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} {level} ")
                    .Append($"[{typeof(Log).Assembly.GetName().Version}, {Environment.OSVersion.VersionString}] ")
                    .AppendLine(message);
                if (exception != null)
                    entry.AppendLine(exception.ToString());

                var text = Scrub(entry.ToString());
                long length = File.Exists(file) ? new FileInfo(file).Length : 0;
                if (length + Encoding.UTF8.GetByteCount(text) > MaxFileBytes)
                {
                    Capped.Add(file);
                    text = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} INFO The log has reached its size limit; nothing more is written today.{Environment.NewLine}";
                }

                File.AppendAllText(file, text, Encoding.UTF8);
            }
        }
        catch (Exception)
        {
            // The log must never be the reason the app fails
        }
    }

    /// <summary>Replaces the user name in Windows profile paths.</summary>
    public static string Scrub(string text) => UserPath.Replace(text, "$1<user>");

    private static void DeleteOldFiles(string folder)
    {
        var cutoff = DateTime.Now.AddDays(-KeepDays);
        foreach (var file in Directory.EnumerateFiles(folder, "DVTReminder-*.log"))
        {
            try
            {
                if (File.GetLastWriteTime(file) < cutoff)
                    File.Delete(file);
            }
            catch (Exception)
            {
                // Try again next start
            }
        }
    }
}
