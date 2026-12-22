using System.Windows.Interop;
using System.Runtime.InteropServices;
using Point = System.Windows.Point;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using ColorConverter = System.Windows.Media.ColorConverter;
namespace Svitlo;
public partial class MainWindow
{
    private bool darkTheme;
    private readonly Dictionary<string, object> lightTheme = new();
    private static string ThemeFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Svitlo", "theme.txt");
    private void InitializeTheme()
    {
        foreach (var key in new[] { "Backdrop", "Glass", "GlassEdge", "PrimaryText", "AccentText", "MutedText", "DropdownText", "DropdownHover", "DropdownSelected", "DropdownBg", "DropdownBorder", "Hero" }) lightTheme[key] = Resources[key];
        try { darkTheme = System.IO.File.ReadAllText(ThemeFile).Trim() == "dark"; } catch { }
        ApplyTheme();
    }
    private static Color ParseColor(string value) => (Color)ColorConverter.ConvertFromString(value);
    private static Brush Solid(string value) => new SolidColorBrush(ParseColor(value));
    private void ApplyTheme()
    {
        if (darkTheme)
        {
            Resources["Backdrop"] = Solid("#202020");
            Resources["Glass"] = Solid("#353535");
            Resources["GlassEdge"] = Solid("#474747");
            Resources["PrimaryText"] = Solid("#F5F4F2");
            Resources["AccentText"] = Solid("#EDB779");
            Resources["MutedText"] = Solid("#BDBAB6");
            Resources["DropdownText"] = Solid("#F5F4F2");
            Resources["DropdownHover"] = Solid("#42403D");
            Resources["DropdownSelected"] = Solid("#514234");
            Resources["DropdownBg"] = Solid("#272727");
            Resources["DropdownBorder"] = Solid("#474747");
            Resources["Hero"] = Solid("#A8362F29");
        }
        else foreach (var pair in lightTheme) Resources[pair.Key] = pair.Value;
        ThemeButton.Header = darkTheme ? "Світла тема" : "Темна тема";
        liquidGlass.Dark = darkTheme ? 1 : 0;
    }
    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        darkTheme = !darkTheme;
        ApplyTheme();
        try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemeFile)!); System.IO.File.WriteAllText(ThemeFile, darkTheme ? "dark" : "light"); } catch { }
    }
}
