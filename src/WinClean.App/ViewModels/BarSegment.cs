using System.Windows.Media;

namespace WinClean.App.ViewModels;

/// <summary>A coloured slice of the stacked storage bar at the top of the window.</summary>
public sealed record BarSegment(string Label, string SizeText, double Weight, Brush Brush);
