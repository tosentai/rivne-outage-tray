using System;
using System.Windows;
using Microsoft.Win32;
namespace Svitlo;
public partial class MainWindow
{
    private const string AutoStartKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AutoStartName = "Svitlo.RivneOutageTray";
    private bool autoStartReady;
    private static string AutoStartCommand => "\"" + (Environment.ProcessPath ?? throw new InvalidOperationException("Не вдалося визначити шлях до програми.")) + "\"";
    private void InitializeAutoStart()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AutoStartKey);
            AutoStartBox.IsChecked = string.Equals(key?.GetValue(AutoStartName) as string, AutoStartCommand, StringComparison.OrdinalIgnoreCase);
        }
        catch { AutoStartBox.IsEnabled = false; AutoStartBox.ToolTip = "Не вдалося перевірити автозапуск"; }
        autoStartReady = true;
    }
    private void AutoStart_Changed(object sender, RoutedEventArgs e)
    {
        if (!autoStartReady) return;
        bool enabled = AutoStartBox.IsChecked == true;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AutoStartKey);
            if (enabled) key.SetValue(AutoStartName, AutoStartCommand, RegistryValueKind.String);
            else key.DeleteValue(AutoStartName, false);
        }
        catch (Exception ex)
        {
            autoStartReady = false;
            AutoStartBox.IsChecked = !enabled;
            autoStartReady = true;
            System.Windows.MessageBox.Show(this, "Не вдалося змінити автозапуск: " + ex.Message, "Світло", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}