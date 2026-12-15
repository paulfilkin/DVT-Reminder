using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DVTReminder.Helpers;
using DVTReminder.Models;

namespace DVTReminder.Windows;

public partial class SettingsWindow : Window
{
    private AppSettings _settings;
    private ObservableCollection<ExerciseViewModel> _exercises;
    private ObservableCollection<AlarmViewModel> _alarms;

    // Check Now (issue 11): MainWindow's update check, with this window as the owner of what it shows
    private readonly Func<Window, Task>? _checkForUpdates;

    public SettingsWindow(AppSettings settings, Func<Window, Task>? checkForUpdates = null)
    {
        InitializeComponent();

        _settings = settings;
        _checkForUpdates = checkForUpdates;
        CheckNowButton.IsEnabled = checkForUpdates != null;
        _exercises = new ObservableCollection<ExerciseViewModel>(
            settings.Exercises.Select(e => new ExerciseViewModel(e)));
        _alarms = new ObservableCollection<AlarmViewModel>(
            settings.ScheduledAlarms.Select(a => new AlarmViewModel(a, settings.Exercises)));

        LoadMonitors();
        LoadSettings();

        // Set version from assembly
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        VersionTextBlock.Text = $"Version {version?.Major}.{version?.Minor}.{version?.Build}";
    }

    private void LoadMonitors()
    {
        var monitors = MonitorHelper.GetMonitors();
        MonitorComboBox.ItemsSource = monitors;
        MonitorComboBox.DisplayMemberPath = "Name";
        MonitorComboBox.SelectedValuePath = "Index";
        MonitorComboBox.SelectedValue = _settings.TargetMonitorIndex;
        if (MonitorComboBox.SelectedValue == null)
            MonitorComboBox.SelectedValue = 0;
    }

    // The figure chosen in the drop-down, saved or not, for the editor's preview
    private ExerciseFigure SelectedFigure => FigureComboBox.SelectedValue as ExerciseFigure? ?? ExerciseFigure.Male;

    private void LoadSettings()
    {
        // Interval
        IntervalTextBox.Text = _settings.ReminderIntervalMinutes.ToString();
        
        // Clive interval
        CliveIntervalTextBox.Text = _settings.CliveIntervalMinutes.ToString();

        // Exercise picture figure (issue 28)
        FigureComboBox.ItemsSource = new[]
        {
            new { Name = "A man", Value = ExerciseFigure.Male },
            new { Name = "A woman", Value = ExerciseFigure.Female }
        };
        FigureComboBox.DisplayMemberPath = "Name";
        FigureComboBox.SelectedValuePath = "Value";
        FigureComboBox.SelectedValue = _settings.ExerciseFigure;

        // Mode - now checkboxes
        IntervalModeCheck.IsChecked = _settings.ReminderMode == ReminderMode.Interval || _settings.ReminderMode == ReminderMode.Both;
        ScheduledModeCheck.IsChecked = _settings.ReminderMode == ReminderMode.Scheduled || _settings.ReminderMode == ReminderMode.Both;

        UpdateModeUI();

        // Updates (issue 11)
        AutoUpdateCheck.IsChecked = _settings.Updates.CheckAutomatically;

        // Lists
        ExerciseListBox.ItemsSource = _exercises;
        AlarmListBox.ItemsSource = _alarms;
        
        // Sort alarms by next firing time
        SortAlarms();
        UpdateAlarmListVisibility();
    }

    private void UpdateModeUI()
    {
        bool isIntervalEnabled = IntervalModeCheck.IsChecked == true;
        IntervalPanel.Opacity = isIntervalEnabled ? 1.0 : 0.5;
        IntervalTextBox.IsEnabled = isIntervalEnabled;
        
        bool isScheduledEnabled = ScheduledModeCheck.IsChecked == true;
        ScheduledHint.Visibility = isScheduledEnabled ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateAlarmListVisibility()
    {
        bool hasAlarms = _alarms.Count > 0;
        AlarmListBox.Visibility = hasAlarms ? Visibility.Visible : Visibility.Collapsed;
        NoAlarmsText.Visibility = hasAlarms ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Sorts alarms by next firing time (Apple-style sorting).
    /// Enabled alarms appear first, sorted by when they'll next fire.
    /// Disabled alarms appear at the end.
    /// </summary>
    private void SortAlarms()
    {
        var exercises = _exercises.Select(vm => vm.ToExercise()).ToList();
        var sortedAlarms = _alarms
            .Select(vm => vm.ToAlarm())
            .OrderBy(a => !a.IsEnabled) // Enabled first
            .ThenBy(a => a.GetNextFiringTime(DateTime.Now))
            .Select(a => new AlarmViewModel(a, exercises))
            .ToList();
        
        _alarms.Clear();
        foreach (var alarm in sortedAlarms)
            _alarms.Add(alarm);
    }

    private void ReminderMode_Changed(object sender, RoutedEventArgs e)
    {
        UpdateModeUI();
    }

    #region Alarm Management

    private void AddAlarm_Click(object sender, RoutedEventArgs e)
    {
        var exercises = _exercises.Select(vm => vm.ToExercise()).ToList();
        if (exercises.Count == 0)
        {
            MessageBox.Show(this, "Please add at least one exercise before creating alarms.",
                "No Exercises", MessageBoxButton.OK, MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 2; // Switch to Exercises tab
            return;
        }

        var editWindow = new EditAlarmWindow(null, exercises);
        editWindow.Owner = this;

        if (editWindow.ShowDialog() == true && editWindow.Alarm != null)
        {
            _alarms.Add(new AlarmViewModel(editWindow.Alarm, exercises));
            SortAlarms();
            UpdateAlarmListVisibility();
        }
    }

    private void EditAlarm_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is AlarmViewModel vm)
        {
            var exercises = _exercises.Select(ex => ex.ToExercise()).ToList();
            var alarm = vm.ToAlarm();
            var editWindow = new EditAlarmWindow(alarm, exercises);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true && editWindow.Alarm != null)
            {
                editWindow.Alarm.Id = alarm.Id; // Preserve ID
                editWindow.Alarm.IsEnabled = vm.IsEnabled; // Preserve enabled state
                var index = _alarms.IndexOf(vm);
                if (index >= 0)
                {
                    _alarms[index] = new AlarmViewModel(editWindow.Alarm, exercises);
                    SortAlarms();
                }
            }
        }
    }

    private void DeleteAlarm_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is AlarmViewModel vm)
        {
            var result = MessageBox.Show(this, 
                $"Delete alarm '{vm.Label}' at {vm.TimeDisplay}?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _alarms.Remove(vm);
                UpdateAlarmListVisibility();
            }
        }
    }

    private void DuplicateAlarm_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is AlarmViewModel vm)
        {
            var exercises = _exercises.Select(ex => ex.ToExercise()).ToList();
            var originalAlarm = vm.ToAlarm();
            var duplicatedAlarm = originalAlarm.Clone();
            
            // Open edit window with the duplicated alarm
            var editWindow = new EditAlarmWindow(duplicatedAlarm, exercises);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true && editWindow.Alarm != null)
            {
                _alarms.Add(new AlarmViewModel(editWindow.Alarm, exercises));
                SortAlarms();
                UpdateAlarmListVisibility();
            }
        }
    }

    private void AlarmEnabled_Changed(object sender, RoutedEventArgs e)
    {
        // Re-sort when enabled state changes
        SortAlarms();
    }

    #endregion

    #region Exercise Management

    private void AddExercise_Click(object sender, RoutedEventArgs e)
    {
        var editWindow = new EditExerciseWindow(null, SelectedFigure);
        editWindow.Owner = this;

        if (editWindow.ShowDialog() == true && editWindow.Exercise != null)
        {
            _exercises.Add(new ExerciseViewModel(editWindow.Exercise));
            RefreshAlarmExerciseNames();
        }
    }

    private void MoveExerciseUp_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ExerciseViewModel vm)
        {
            var index = _exercises.IndexOf(vm);
            if (index > 0)
            {
                _exercises.Move(index, index - 1);
                RefreshAlarmExerciseNames();
            }
        }
    }

    private void MoveExerciseDown_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ExerciseViewModel vm)
        {
            var index = _exercises.IndexOf(vm);
            if (index < _exercises.Count - 1)
            {
                _exercises.Move(index, index + 1);
                RefreshAlarmExerciseNames();
            }
        }
    }

    private void EditExercise_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ExerciseViewModel vm)
        {
            var exercise = vm.ToExercise();
            var editWindow = new EditExerciseWindow(exercise, SelectedFigure);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true && editWindow.Exercise != null)
            {
                var index = _exercises.IndexOf(vm);
                if (index >= 0)
                {
                    _exercises[index] = new ExerciseViewModel(editWindow.Exercise);
                    RefreshAlarmExerciseNames();
                }
            }
        }
    }

    private void DuplicateExercise_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ExerciseViewModel vm)
        {
            var exercise = vm.ToExercise();
            // Create a copy with "(Copy)" appended to name
            var duplicated = new Exercise
            {
                Name = exercise.Name + " (Copy)",
                Description = exercise.Description,
                ImagePath = exercise.ImagePath
            };
            
            var editWindow = new EditExerciseWindow(duplicated, SelectedFigure);
            editWindow.Owner = this;

            if (editWindow.ShowDialog() == true && editWindow.Exercise != null)
            {
                // Insert after the original
                var index = _exercises.IndexOf(vm);
                if (index >= 0 && index < _exercises.Count - 1)
                {
                    _exercises.Insert(index + 1, new ExerciseViewModel(editWindow.Exercise));
                }
                else
                {
                    _exercises.Add(new ExerciseViewModel(editWindow.Exercise));
                }
                RefreshAlarmExerciseNames();
            }
        }
    }

    private void DeleteExercise_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ExerciseViewModel vm)
        {
            var result = MessageBox.Show(this, 
                $"Delete exercise '{vm.Name}'?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _exercises.Remove(vm);
                RefreshAlarmExerciseNames();
            }
        }
    }

    private void ResetExercises_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ResetExercisesDialog();
        dialog.Owner = this;
        
        if (dialog.ShowDialog() == true)
        {
            var defaultExercises = SettingsManager.GetDefaultExercises();
            
            if (dialog.ResetAll)
            {
                // Replace all exercises with defaults
                _exercises.Clear();
                foreach (var ex in defaultExercises)
                {
                    _exercises.Add(new ExerciseViewModel(ex));
                }
            }
            else
            {
                // Add missing default exercises only
                foreach (var defaultEx in defaultExercises)
                {
                    bool exists = _exercises.Any(e => 
                        e.Name.Equals(defaultEx.Name, System.StringComparison.OrdinalIgnoreCase) &&
                        e.ImagePath != null && e.ImagePath.StartsWith("pack://"));
                    
                    if (!exists)
                    {
                        _exercises.Add(new ExerciseViewModel(defaultEx));
                    }
                }
            }
            
            RefreshAlarmExerciseNames();
        }
    }

    private void RefreshAlarmExerciseNames()
    {
        var exercises = _exercises.Select(vm => vm.ToExercise()).ToList();
        var updatedAlarms = _alarms.Select(a => new AlarmViewModel(a.ToAlarm(), exercises)).ToList();
        _alarms.Clear();
        foreach (var alarm in updatedAlarms)
            _alarms.Add(alarm);
    }

    #endregion

    private void VersionLink_Click(object sender, MouseButtonEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "https://multifarious.filkin.com/product/dvt-reminder/",
            UseShellExecute = true
        });
    }

    /// <summary>Checks for updates now, whether or not the automatic check is on (issue 11).</summary>
    private async void CheckNow_Click(object sender, RoutedEventArgs e)
    {
        if (_checkForUpdates == null)
            return;

        CheckNowButton.IsEnabled = false;
        var cursor = Cursor;
        Cursor = Cursors.AppStarting;
        try
        {
            await _checkForUpdates(this);
        }
        catch (Exception ex)
        {
            App.ReportError("Unexpected error while checking for updates from Settings", ex);
        }
        finally
        {
            Cursor = cursor;
            CheckNowButton.IsEnabled = true;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        bool useInterval = IntervalModeCheck.IsChecked == true;
        bool useScheduled = ScheduledModeCheck.IsChecked == true;

        // Must have at least one mode enabled
        if (!useInterval && !useScheduled)
        {
            MessageBox.Show(this, 
                "Please enable at least one reminder mode (Fixed Interval or Scheduled Times).",
                "No Mode Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 0;
            return;
        }

        // Validate interval if enabled.  When it isn't, the box's value is kept only if it is valid (issue 13).
        bool intervalValid = int.TryParse(IntervalTextBox.Text, out int interval) && AppSettings.IsValidInterval(interval);
        if (useInterval && !intervalValid)
        {
            MessageBox.Show(this, 
                $"Please enter a reminder interval from {AppSettings.MinIntervalMinutes} to {AppSettings.MaxIntervalMinutes} minutes.",
                "Invalid Input",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 0;
            return;
        }

        // Validate Clive interval
        if (!int.TryParse(CliveIntervalTextBox.Text, out int cliveInterval) || !AppSettings.IsValidInterval(cliveInterval))
        {
            MessageBox.Show(this, 
                $"Please enter a Clive interval from {AppSettings.MinIntervalMinutes} to {AppSettings.MaxIntervalMinutes} minutes.",
                "Invalid Input",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 0;
            return;
        }

        if (_exercises.Count == 0)
        {
            MessageBox.Show(this, 
                "Please add at least one exercise.",
                "No Exercises",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 2;
            return;
        }

        // Validate scheduled mode has alarms
        if (useScheduled && _alarms.Count == 0)
        {
            MessageBox.Show(this, 
                "Please add at least one scheduled alarm, or disable Scheduled Times.",
                "No Alarms",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            MainTabControl.SelectedIndex = 1;
            return;
        }

        // Determine mode
        ReminderMode mode;
        if (useInterval && useScheduled)
            mode = ReminderMode.Both;
        else if (useScheduled)
            mode = ReminderMode.Scheduled;
        else
            mode = ReminderMode.Interval;

        // Save settings
        _settings.TargetMonitorIndex = (int)(MonitorComboBox.SelectedValue ?? 0);
        _settings.ExerciseFigure = SelectedFigure;
        if (intervalValid)
            _settings.ReminderIntervalMinutes = interval;
        _settings.CliveIntervalMinutes = cliveInterval;
        _settings.ReminderMode = mode;
        _settings.Exercises = _exercises.Select(vm => vm.ToExercise()).ToList();
        _settings.ScheduledAlarms = _alarms.Select(vm => vm.ToAlarm()).ToList();
        _settings.Updates.CheckAutomatically = AutoUpdateCheck.IsChecked == true;

        // Reset exercise index if out of range
        if (_settings.CurrentExerciseIndex >= _settings.Exercises.Count)
            _settings.CurrentExerciseIndex = 0;

        // Update alarm exercise indices if exercises were reordered/deleted
        foreach (var alarm in _settings.ScheduledAlarms)
        {
            if (alarm.ExerciseIndex >= _settings.Exercises.Count)
                alarm.ExerciseIndex = 0;
        }

        if (!SettingsManager.Save(_settings))
        {
            MessageBox.Show(this, 
                "Your settings couldn't be saved.  Close any program that has the settings file open, and try again.",
                "Settings Not Saved",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

public class ExerciseViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public bool IncludeInInterval { get; set; } = true;
    public bool HasImage => !string.IsNullOrEmpty(ImagePath);
    public string ScheduledOnlyIndicator => IncludeInInterval ? "" : "⏰";
    public string ScheduledOnlyTooltip => IncludeInInterval ? "" : "Scheduled alarms only";

    public ExerciseViewModel() { }

    public ExerciseViewModel(Exercise exercise)
    {
        Name = exercise.Name;
        Description = exercise.Description;
        ImagePath = exercise.ImagePath;
        IncludeInInterval = exercise.IncludeInInterval;
    }

    public Exercise ToExercise() => new Exercise
    {
        Name = Name,
        Description = Description,
        ImagePath = ImagePath,
        IncludeInInterval = IncludeInInterval
    };
}

public class AlarmViewModel
{
    public System.Guid Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public string TimeDisplay { get; set; } = string.Empty;
    public string RepeatDisplay { get; set; } = string.Empty;
    public string ExerciseName { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public DateTime NextFiringTime { get; set; } = DateTime.MaxValue;
    
    private readonly ScheduledAlarm _alarm;

    public AlarmViewModel(ScheduledAlarm alarm, System.Collections.Generic.List<Exercise> exercises)
    {
        _alarm = alarm;
        Id = alarm.Id;
        Label = alarm.Label;
        TimeDisplay = alarm.TimeDisplay;
        RepeatDisplay = alarm.RepeatDisplay;
        IsEnabled = alarm.IsEnabled;
        NextFiringTime = alarm.GetNextFiringTime(DateTime.Now);
        
        if (alarm.ExerciseIndex >= 0 && alarm.ExerciseIndex < exercises.Count)
            ExerciseName = exercises[alarm.ExerciseIndex].Name;
        else
            ExerciseName = "(Unknown exercise)";
    }

    public ScheduledAlarm ToAlarm()
    {
        var alarm = new ScheduledAlarm
        {
            Id = _alarm.Id,
            Label = _alarm.Label,
            Hour = _alarm.Hour,
            Minute = _alarm.Minute,
            RepeatDays = _alarm.RepeatDays,
            ExerciseIndex = _alarm.ExerciseIndex,
            IsEnabled = IsEnabled
        };
        return alarm;
    }
}
