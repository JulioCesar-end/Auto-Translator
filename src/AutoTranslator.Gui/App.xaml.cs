using System.IO;
using System.Windows;

namespace AutoTranslator.Gui;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.ApplyFromSettings(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoTranslator",
            "settings.json"));
    }
}
