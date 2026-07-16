using System;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace TokenMonitor.Views;

public partial class WebViewLoginWindow : Window
{
    private readonly CoreWebView2Environment _environment;

    public WebViewLoginWindow(CoreWebView2Environment environment)
    {
        InitializeComponent();
        _environment = environment;
        Loaded += Window_Loaded;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoginWebView.EnsureCoreWebView2Async(_environment);
            LoginWebView.CoreWebView2.Navigate("https://platform.xiaomimimo.com/console/plan-manage");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"无法启动 WebView2：{ex.Message}", "登录失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void Complete_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
