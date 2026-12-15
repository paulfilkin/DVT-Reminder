using System.Windows;

namespace DVTReminder.Windows;

public partial class ResetExercisesDialog : Window
{
    public bool ResetAll { get; private set; }

    public ResetExercisesDialog()
    {
        InitializeComponent();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        ResetAll = ResetAllRadio.IsChecked == true;
        
        // Extra confirmation for destructive reset
        if (ResetAll)
        {
            var result = MessageBox.Show(this, 
                "Are you sure you want to delete ALL exercises and reset to defaults?\n\nThis will permanently remove any custom exercises you have added.",
                "Confirm Reset All",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            
            if (result != MessageBoxResult.Yes)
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
