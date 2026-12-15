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
        ImagePathTextBox.Text = string.Empty;
        ImagePreviewBorder.Visibility = Visibility.Collapsed;
        ImagePreview.Source = null;
    }

    private void LoadImagePreview(string? imagePath)
    {
        imagePath = ExerciseImages.Resolve(imagePath, _figure);
        if (string.IsNullOrEmpty(imagePath))
        {
            ImagePreviewBorder.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            
            if (imagePath.StartsWith("pack://"))
            {
                bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
            }
            else if (File.Exists(imagePath))
            {
                bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
            }
            else
            {
                ImagePreviewBorder.Visibility = Visibility.Collapsed;
                return;
            }
            
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            
            ImagePreview.Source = bitmap;
            ImagePreviewBorder.Visibility = Visibility.Visible;
        }
        catch
        {
            ImagePreviewBorder.Visibility = Visibility.Collapsed;
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameTextBox.Text.Trim();
        
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show("Please enter an exercise name.", "Validation Error", 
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
