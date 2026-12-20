using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;
using Color = System.Windows.Media.Color;
using Brush = System.Windows.Media.Brush;
using ColorConverter = System.Windows.Media.ColorConverter;
using Point = System.Windows.Point;
namespace Svitlo;
public partial class MainWindow
{
    private bool darkTheme;
    private readonly Dictionary<string, object> lightTheme = new();
    private static string ThemeFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Svitlo", "theme.txt");
    private void InitializeTheme()
    {
        foreach (var key in new[] { "BlueGlass", "HeroCaption", "HeroSub", "ControlAccent", "Backdrop", "Glass", "GlassEdge", "PrimaryText", "AccentText", "MutedText", "SubtleText", "DropdownText", "DropdownHover", "DropdownSelected", "DropdownBg", "DropdownBorder", "GlowBlue", "GlowPurple" }) lightTheme[key] = Resources[key];
        try { darkTheme = System.IO.File.ReadAllText(ThemeFile).Trim() == "dark"; } catch { }
        SourceInitialized += (_, _) => ApplyTitleBar();
        ApplyTheme();
    }
    private static Color ParseColor(string value) => (Color)ColorConverter.ConvertFromString(value);
    private static Brush Solid(string value) => new SolidColorBrush(ParseColor(value));
    private static Brush Gradient(params string[] colors)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        for (int i = 0; i < colors.Length; i++) brush.GradientStops.Add(new GradientStop(ParseColor(colors[i]), (double)i / (colors.Length - 1)));
        return brush;
    }
    private void ApplyTheme()
    {
        if (darkTheme)
        {
            Resources["Backdrop"] = Gradient("#FF090909", "#FF181410", "#FF0C0C0C");
            Resources["Glass"] = Gradient("#E6262626", "#E51B1B1B", "#E626211C");
            Resources["GlassEdge"] = Gradient("#A85B4A38", "#704D3D2F", "#504D3D2F");
            Resources["PrimaryText"] = Solid("#F5F3EF");
            Resources["AccentText"] = Solid("#FFAD32");
            Resources["MutedText"] = Solid("#BDB5AB");
            Resources["SubtleText"] = Solid("#928C84");
            Resources["DropdownText"] = Solid("#F7F3ED");
            Resources["DropdownHover"] = Solid("#4C3824");
            Resources["DropdownSelected"] = Solid("#60401E");
            Resources["DropdownBg"] = Solid("#F21B1917");
            Resources["DropdownBorder"] = Solid("#76593A");
            Resources["GlowBlue"] = Solid("#30FF8C00");
            Resources["GlowPurple"] = Solid("#20B65A08");
            Resources["BlueGlass"] = Gradient("#FF9A4500", "#FFB65300", "#FF8C3D00");
            Resources["HeroCaption"] = Solid("#FFE2BD");
            Resources["HeroSub"] = Solid("#FFF0DD");
            Resources["ControlAccent"] = Solid("#C65B00");
        }
        else foreach (var pair in lightTheme) Resources[pair.Key] = pair.Value;
        ThemeButton.Content = darkTheme ? "\u2600" : "\u263E";
        ThemeButton.ToolTip = darkTheme ? "Світла тема" : "Темна тема";
        ApplyTitleBar();
    }
    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        darkTheme = !darkTheme;
        ApplyTheme();
        try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemeFile)!); System.IO.File.WriteAllText(ThemeFile, darkTheme ? "dark" : "light"); } catch { }
    }
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    private void ApplyTitleBar()
    {
        try { var hwnd = new WindowInteropHelper(this).Handle; if (hwnd != IntPtr.Zero) { int flag = darkTheme ? 1 : 0; DwmSetWindowAttribute(hwnd, 20, ref flag, sizeof(int)); } } catch { }
    }
}