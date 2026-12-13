using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace DVTReminder.Windows;

public partial class CliveDialog : Window
{
    public bool UserConfirmed { get; private set; }
    
    public CliveDialog(string message, string cliveImagePath)
    {
        InitializeComponent();
        
        MessageText.Text = message;
        
        // Load Clive image
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(cliveImagePath, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            CliveImage.Source = bitmap;
        }
        catch
        {
            // Image not found - leave empty
        }
    }

    private void Yes_Click(object sender, RoutedEventArgs e)
    {
        UserConfirmed = true;
        DialogResult = true;
        Close();
    }

    private void No_Click(object sender, RoutedEventArgs e)
    {
        UserConfirmed = false;
        DialogResult = true;
        Close();
    }
}
