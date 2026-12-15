using System.Collections.Generic;
using System.Linq;
using System.Windows;
using DVTReminder.Models;

namespace DVTReminder.Windows;

public partial class EditAlarmWindow : Window
{
    private readonly List<Exercise> _exercises;
    
    public ScheduledAlarm? Alarm { get; private set; }

    public EditAlarmWindow(ScheduledAlarm? existingAlarm, List<Exercise> exercises)
    {
        InitializeComponent();
        
        _exercises = exercises;
        
        // Populate hour combo (00-23)
        for (int i = 0; i < 24; i++)
        {
            HourComboBox.Items.Add(i.ToString("D2"));
        }
        
        // Populate minute combo (00-59, in 5-minute increments)
        for (int i = 0; i < 60; i += 5)
        {
            MinuteComboBox.Items.Add(i.ToString("D2"));
        }
        
        // Populate exercise combo
        ExerciseComboBox.ItemsSource = _exercises;
        
        if (existingAlarm != null)
        {
            // Editing existing alarm
            Title = "Edit Alarm";
            LoadAlarm(existingAlarm);
        }
        else
        {
            // New alarm - set defaults
            Title = "Add Alarm";
            HourComboBox.SelectedIndex = 9; // 09:00
            MinuteComboBox.SelectedIndex = 0; // :00
            
            // Default to weekdays
            MondayCheck.IsChecked = true;
            TuesdayCheck.IsChecked = true;
            WednesdayCheck.IsChecked = true;
            ThursdayCheck.IsChecked = true;
            FridayCheck.IsChecked = true;
            
            if (_exercises.Count > 0)
                ExerciseComboBox.SelectedIndex = 0;
        }
    }

    private void LoadAlarm(ScheduledAlarm alarm)
    {
        HourComboBox.SelectedIndex = alarm.Hour;
        
        // Find closest 5-minute increment
        int minuteIndex = alarm.Minute / 5;
        if (minuteIndex >= MinuteComboBox.Items.Count)
            minuteIndex = 0;
        MinuteComboBox.SelectedIndex = minuteIndex;
        
        LabelTextBox.Text = alarm.Label;
        
        // Set day checkboxes
        MondayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Monday);
        TuesdayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Tuesday);
        WednesdayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Wednesday);
        ThursdayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Thursday);
        FridayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Friday);
        SaturdayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Saturday);
        SundayCheck.IsChecked = alarm.RepeatDays.HasFlag(DaysOfWeek.Sunday);
        
        // Set exercise
        if (alarm.ExerciseIndex >= 0 && alarm.ExerciseIndex < _exercises.Count)
            ExerciseComboBox.SelectedIndex = alarm.ExerciseIndex;
        else if (_exercises.Count > 0)
            ExerciseComboBox.SelectedIndex = 0;
    }

    private DaysOfWeek GetSelectedDays()
    {
        var days = DaysOfWeek.None;
        
        if (MondayCheck.IsChecked == true) days |= DaysOfWeek.Monday;
        if (TuesdayCheck.IsChecked == true) days |= DaysOfWeek.Tuesday;
        if (WednesdayCheck.IsChecked == true) days |= DaysOfWeek.Wednesday;
        if (ThursdayCheck.IsChecked == true) days |= DaysOfWeek.Thursday;
        if (FridayCheck.IsChecked == true) days |= DaysOfWeek.Friday;
        if (SaturdayCheck.IsChecked == true) days |= DaysOfWeek.Saturday;
        if (SundayCheck.IsChecked == true) days |= DaysOfWeek.Sunday;
        
        return days;
    }

    private void Weekdays_Click(object sender, RoutedEventArgs e)
    {
        MondayCheck.IsChecked = true;
        TuesdayCheck.IsChecked = true;
        WednesdayCheck.IsChecked = true;
        ThursdayCheck.IsChecked = true;
        FridayCheck.IsChecked = true;
        SaturdayCheck.IsChecked = false;
        SundayCheck.IsChecked = false;
    }

    private void EveryDay_Click(object sender, RoutedEventArgs e)
    {
        MondayCheck.IsChecked = true;
        TuesdayCheck.IsChecked = true;
        WednesdayCheck.IsChecked = true;
        ThursdayCheck.IsChecked = true;
        FridayCheck.IsChecked = true;
        SaturdayCheck.IsChecked = true;
        SundayCheck.IsChecked = true;
    }

    private void ClearDays_Click(object sender, RoutedEventArgs e)
    {
        MondayCheck.IsChecked = false;
        TuesdayCheck.IsChecked = false;
        WednesdayCheck.IsChecked = false;
        ThursdayCheck.IsChecked = false;
        FridayCheck.IsChecked = false;
        SaturdayCheck.IsChecked = false;
        SundayCheck.IsChecked = false;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        // Validation
        if (string.IsNullOrWhiteSpace(LabelTextBox.Text))
        {
            MessageBox.Show(this, "Please enter a label for the alarm.", "Validation", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectedDays = GetSelectedDays();
        if (selectedDays == DaysOfWeek.None)
        {
            MessageBox.Show(this, "Please select at least one day for the alarm to repeat.", "Validation", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ExerciseComboBox.SelectedIndex < 0)
        {
            MessageBox.Show(this, "Please select an exercise.", "Validation", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // Create/update alarm
        Alarm = new ScheduledAlarm
        {
            Hour = HourComboBox.SelectedIndex,
            Minute = MinuteComboBox.SelectedIndex * 5,
            Label = LabelTextBox.Text.Trim(),
            RepeatDays = selectedDays,
            ExerciseIndex = ExerciseComboBox.SelectedIndex,
            IsEnabled = true
        };

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
