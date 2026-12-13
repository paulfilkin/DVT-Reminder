namespace DVTReminder.Models;

public class Exercise
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImagePath { get; set; }

    /// <summary>
    /// When true, this exercise appears in the fixed interval rotation.
    /// When false, it only appears when assigned to a scheduled alarm.
    /// Default is true for backwards compatibility.
    /// </summary>
    public bool IncludeInInterval { get; set; } = true;
}