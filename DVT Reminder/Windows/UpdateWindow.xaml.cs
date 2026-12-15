using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using DVTReminder.Helpers;
using DVTReminder.Updates;

namespace DVTReminder.Windows;

/// <summary>
/// Offers a newer version: what it is, its release notes, and Install, which downloads and verifies the installer
/// here with a progress bar.  The window closes with DialogResult true and <see cref="InstallerPath"/> set only when
/// the file passed every check; starting the installer is the caller's.  Based on Vocabula's Updates/UpdateWindow.cs,
/// in this app's style (issue 11, TDD 7.11).
/// </summary>
public partial class UpdateWindow : Window
{
    private readonly UpdateClient _client;
    private readonly UpdateInfo _info;
    private readonly string _installText;
    private CancellationTokenSource? _cancel;

    /// <summary>The verified installer, once Install has finished.</summary>
    public string? InstallerPath { get; private set; }

    public UpdateWindow(UpdateClient client, UpdateInfo info, bool required)
    {
        InitializeComponent();
        _client = client;
        _info = info;

        HeadingText.Text = required
            ? $"DVT Reminder {info.Version} is needed"
            : $"DVT Reminder {info.Version} is available";

        var about = required
            ? $"You have {client.Current}, which the update server no longer supports."
            : $"You have {client.Current}.";
        if (info.PublishedAt is { } at)
            about += $" Published {at.ToLocalTime().ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("en-GB"))}.";
        AboutText.Text = about;

        var notes = UpdateService.PlainNotes(info.Notes);
        NotesText.Text = notes.Length > 0 ? notes : "The release has no notes.";

        _installText = $"Install ({Size(info.Size)})";
        InstallButton.Content = _installText;

        Closing += (_, e) =>
        {
            // Closing the window while it downloads stops the download first.
            if (_cancel != null)
            {
                _cancel.Cancel();
                e.Cancel = InstallerPath == null && DialogResult != true;
            }
        };
    }

    /// <summary>Megabytes (1024 x 1024 bytes) to one decimal, as the other multifarious apps show a download's size.</summary>
    private static string Size(long bytes) =>
        Math.Round(bytes / (1024.0 * 1024.0), 1).ToString("F1", CultureInfo.CurrentCulture) + " MB";

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await InstallAsync();
        }
        catch (Exception ex)
        {
            // An async void handler's error would otherwise reach the app-wide handler with no context.
            App.ReportError("Unexpected error while installing an update", ex);
        }
    }

    private void Later_Click(object sender, RoutedEventArgs e)
    {
        if (_cancel != null)
            _cancel.Cancel();
        else
            Close();
    }

    private async Task InstallAsync()
    {
        // While the download runs the button reads "Downloading..." and can't be pressed again.
        InstallButton.Content = "Downloading...";
        InstallButton.IsEnabled = false;
        LaterButton.Content = "Cancel";
        ProblemText.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Visible;
        DownloadProgress.Value = 0;
        ProgressText.Text = "Downloading...";
        Cursor = Cursors.AppStarting;
        _cancel = new CancellationTokenSource();
        try
        {
            var progress = new Progress<(long Done, long Total)>(p =>
            {
                double share = p.Total > 0 ? (double)p.Done / p.Total : 0;
                DownloadProgress.Value = share;
                ProgressText.Text = p.Done >= p.Total
                    ? "Checking the download..."
                    : $"Downloading: {(int)(share * 100)}% of {Size(p.Total)}";
            });
            InstallerPath = await _client.DownloadAndVerifyAsync(_info, UpdateService.TempFolder, UpdateService.InstallerStem,
                progress, _cancel.Token);
            ProgressText.Text = "The download is checked and genuine.";
            DialogResult = true;
        }
        catch (OperationCanceledException)
        {
            ProgressPanel.Visibility = Visibility.Collapsed;
            ShowProblem("The download was cancelled.");
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            ProgressPanel.Visibility = Visibility.Collapsed;
            Log.Warning("The update couldn't be downloaded", ex);
            var reason = ex is UpdateException u ? UpdateService.Describe(u.Failure) : ex.Message;
            ShowProblem($"The update can't be installed. {reason}");
        }
        finally
        {
            _cancel?.Dispose();
            _cancel = null;
            Cursor = null;
            if (InstallerPath == null)
            {
                InstallButton.Content = _installText;
                InstallButton.IsEnabled = true;
                LaterButton.Content = "Later";
            }
        }
    }

    private void ShowProblem(string problem)
    {
        ProblemText.Text = problem;
        ProblemText.Visibility = Visibility.Visible;
    }
}
