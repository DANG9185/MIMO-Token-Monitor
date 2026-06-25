using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TokenMonitor.Services;

namespace TokenMonitor.Views;

public partial class MonitorPanel : Page
{
    private readonly UsageTracker _usageTracker;

    public MonitorPanel(UsageTracker usageTracker)
    {
        InitializeComponent();
        _usageTracker = usageTracker;
        DataContext = _usageTracker;

        Loaded += OnLoaded;
        ProgressGrid.SizeChanged += ProgressGrid_SizeChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _usageTracker.PropertyChanged += UsageTracker_PropertyChanged;
        UpdateProgressFill();
    }

    private void UsageTracker_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UsageTracker.UsagePercent))
            UpdateProgressFill();
    }

    private void ProgressGrid_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateProgressFill();
    }

    private void UpdateProgressFill()
    {
        if (ProgressGrid.ActualWidth > 0)
        {
            var percent = Math.Min(_usageTracker.UsagePercent, 100);
            ProgressFill.Width = ProgressGrid.ActualWidth * percent / 100;
        }
    }
}
