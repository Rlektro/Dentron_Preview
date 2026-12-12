using System.IO;
using System.Windows;

namespace Dentron;

internal static class AppTheme
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dentron", "theme.txt");

    public static bool IsDark { get; private set; }

    public static void Restore()
    {
        try
        {
            if (File.Exists(SettingsPath) && File.ReadAllText(SettingsPath).Trim() == "Dark")
                Apply(true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning(error.Message);
        }
    }

    public static void Toggle()
    {
        Apply(!IsDark);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, IsDark ? "Dark" : "Light");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Trace.TraceWarning(error.Message);
        }
    }

    private static void Apply(bool dark)
    {
        var application = Application.Current;
        var dictionaries = application.Resources.MergedDictionaries;
        var palette = dictionaries.Single(item =>
            item.Source?.OriginalString.Contains("Dentron.Ui;component/Themes/") == true);
        string name = dark ? "Dark" : "Light";
        var replacement = new ResourceDictionary
        {
            Source = new Uri($"/Dentron.Ui;component/Themes/{name}.xaml", UriKind.Relative)
        };
        dictionaries[dictionaries.IndexOf(palette)] = replacement;
        IsDark = dark;
    }
}
