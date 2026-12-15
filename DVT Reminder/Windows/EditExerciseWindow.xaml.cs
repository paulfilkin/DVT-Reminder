using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using DVTReminder.Helpers;
using DVTReminder.Models;
using Microsoft.Win32;

namespace DVTReminder.Windows;

public partial class EditExerciseWindow : Window
{
    public Exercise? Exercise { get; private set; }

    // The figure chosen in Settings, so the preview matches the reminder (issue 28)
    private readonly ExerciseFigure _figure;

    // Counts previews loaded, so a picture that finishes late doesn't replace a newer choice
    private int _previewLoadId;

    public EditExerciseWindow(Exercise? exercise, ExerciseFigure figure = ExerciseFigure.Male)
    {
        InitializeComponent();
        _figure = figure;

        if (exercise != null)
        {
            NameTextBox.Text = exercise.Name;
            DescriptionTextBox.Text = exercise.Description;
            ImagePathTextBox.Text = exercise.ImagePath ?? string.Empty;
            IncludeInIntervalCheckBox.IsChecked = exercise.IncludeInInterval;
            LoadImagePreview(exercise.ImagePath);
        }
    }

    private void BrowseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.gif;*.bmp)|*.png;*.jpg;*.jpeg;*.gif;*.bmp|All files (*.*)|*.*",
            Title = "Select Exercise Image"
        };

        if (dialog.ShowDialog() == true)
        {
            ImagePathTextBox.Text = dialog.FileName;
            LoadImagePreview(dialog.FileName);
        }
    }

    private void ClearImage_Click(object sender, RoutedEventArgs e)
    {
        _previewLoadId++; // A picture still loading mustn't come back
        ImagePathTextBox.Text = string.Empty;
        ImagePreviewBorder.Visibility = Visibility.Collapsed;
        ImagePreview.Source = null;
    }

    private void LoadImagePreview(string? imagePath)
    {
        int loadId = ++_previewLoadId;
        ImagePreview.Source = null;
        ImagePreviewBorder.Visibility = Visibility.Collapsed;

        imagePath = ExerciseImages.Resolve(imagePath, _figure);
        if (string.IsNullOrEmpty(imagePath))
            return;

        try
        {
            if (imagePath.StartsWith("pack://"))
            {
                ImagePreview.Source = ExerciseImages.LoadResource(imagePath);
                ImagePreviewBorder.Visibility = Visibility.Visible;
            }
            else
            {
                // A file: loaded off the UI thread, so a slow network drive can't block the editor (issue 16)
                LoadFilePreview(loadId, imagePath);
            }
        }
        catch (Exception ex)
        {
            Log.Warning($"Couldn't load the picture preview: {imagePath}", ex);
        }
    }

    private async void LoadFilePreview(int loadId, string imagePath)
    {
        try
        {
            var bitmap = await ExerciseImages.LoadFileAsync(imagePath);
            if (bitmap == null || loadId != _previewLoadId)
                return;

            ImagePreview.Source = bitmap;
            ImagePreviewBorder.Visibility = Visibility.Visible;
        }
        catch (Exception ex)
        {
            Log.Warning($"Couldn't load the picture preview: {imagePath}", ex);
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show(this, "Please enter an exercise name.", "Validation Error", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            NameTextBox.Focus();
            return;
        }

        Exercise = new Exercise
        {
            Name = name,
            Description = DescriptionTextBox.Text.Trim(),
            ImagePath = string.IsNullOrEmpty(ImagePathTextBox.Text) ? null : ImagePathTextBox.Text,
            IncludeInInterval = IncludeInIntervalCheckBox.IsChecked == true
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
