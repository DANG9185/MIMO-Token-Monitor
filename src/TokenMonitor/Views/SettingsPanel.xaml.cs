using System;
using System.Windows;
using System.Windows.Controls;
using TokenMonitor.Models;
using TokenMonitor.Services;

namespace TokenMonitor.Views;

public partial class SettingsPanel : Page
{
    private readonly AppSettings _settings;
    private readonly PersistenceService _persistenceService;
    private readonly Action? _onSettingsSaved;

    public SettingsPanel(AppSettings settings, PersistenceService persistenceService, Action? onSettingsSaved = null)
    {
        InitializeComponent();
        _settings = settings;
        _persistenceService = persistenceService;
        _onSettingsSaved = onSettingsSaved;

        DataContext = _settings;
        CookiePasswordBox.Password = _settings.Scraper.Cookie;
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService?.CanGoBack == true)
            NavigationService.GoBack();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _settings.Scraper.Cookie = CookiePasswordBox.Password;

        if (_settings.General.RefreshIntervalSeconds < 5)
        {
            _settings.General.RefreshIntervalSeconds = 5;
            MessageBox.Show("刷新间隔最小为 5 秒，已自动调整", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        else if (_settings.General.RefreshIntervalSeconds > 3600)
        {
            _settings.General.RefreshIntervalSeconds = 3600;
            MessageBox.Show("刷新间隔最大为 3600 秒，已自动调整", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        _persistenceService.SaveSettings(_settings);
        _onSettingsSaved?.Invoke();
        MessageBox.Show("设置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
