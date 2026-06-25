using System;
using System.IO;
using System.Windows;

namespace TokenMonitor;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var runtimePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mimo_runtime");
        Directory.CreateDirectory(runtimePath);
        Directory.CreateDirectory(Path.Combine(runtimePath, "logs"));
    }
}
