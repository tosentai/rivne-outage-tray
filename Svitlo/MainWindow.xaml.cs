using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;
namespace Svitlo;
public partial class MainWindow : Window {
    private const string Url = "https://www.roe.vsei.ua/disconnections/";
    private readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly Forms.NotifyIcon tray;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMinutes(15) };
    private bool exiting;
    private bool loading;
    private bool hasData;
    private DateTime lastSuccess;
    public MainWindow() {
        InitializeComponent();
        InitializeTheme();
        InitializeAutoStart();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Svitlo/1.0");
        tray = new Forms.NotifyIcon { Icon = Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? Drawing.SystemIcons.Information, Text = "Світло · черга 5.2", Visible = true };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Відкрити", null, (_, _) => OpenWindow());
        menu.Items.Add("Оновити", null, async (_, _) => await RefreshAsync());
        menu.Items.Add("Вийти", null, (_, _) => { exiting = true; Close(); });
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => OpenWindow();
        var tipTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; tipTimer.Tick += (_, _) => UpdateTrayTip(); Closed += (_, _) => tipTimer.Stop(); tipTimer.Start();
        Closing += OnClosing;
        Loaded += async (_, _) => await RefreshAsync();
        timer.Tick += async (_, _) => await RefreshAsync();
        timer.Start();
        QueueBox.ItemsSource = Enumerable.Range(1, 6).SelectMany(n => new[] { $"{n}.1", $"{n}.2" }).ToArray();
        QueueBox.SelectedItem = LoadQueue();
        ApplyQueueLabel();
    }
    private void OpenWindow() { Show(); WindowState = WindowState.Normal; Activate(); }
    private void OnClosing(object? sender, CancelEventArgs e) { if (!exiting) { e.Cancel = true; Hide(); } else { timer.Stop(); tray.Visible = false; tray.Dispose(); client.Dispose(); } }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    private void Source_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
    private string SelectedQueue => QueueBox.SelectedItem as string ?? "5.2";
    private static string SettingsPath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Svitlo", "queue.txt");
    private static string LoadQueue() { try { var q = System.IO.File.ReadAllText(SettingsPath).Trim(); return Regex.IsMatch(q, @"^[1-6]\.[12]$") ? q : "5.2"; } catch { return "5.2"; } }
    private static void SaveQueue(string q) { try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsPath)!); System.IO.File.WriteAllText(SettingsPath, q); } catch { } }
    private void ApplyQueueLabel() { QueueCaption.Text = $"РІВНЕ · ЧЕРГА {SelectedQueue}"; Title = $"Світло · Черга {SelectedQueue}"; traySchedule = null; trayStale = false; UpdateTrayTip(); }
    private async void Queue_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e) { if (!IsLoaded) return; SaveQueue(SelectedQueue); ApplyQueueLabel(); hasData = false; TodayHours.Text = TomorrowHours.Text = "Завантаження…"; StatusText.Text = "Завантажуємо графік…"; await RefreshAsync(); }
    private async Task RefreshAsync() {
        if (loading) return;
        loading = true;
        UpdatedText.Text = "Оновлюємо графік…";
        try {
            using var response = await client.GetAsync(Url);
            response.EnsureSuccessStatusCode();
            var html = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync());
            var schedule = ParseSchedule(html, SelectedQueue);
            traySchedule = schedule; trayStale = false; UpdateTrayTip();
            var today = DateTime.Today.ToString("dd.MM.yyyy");
            var tomorrow = DateTime.Today.AddDays(1).ToString("dd.MM.yyyy");
            TodayDate.Text = today; TomorrowDate.Text = tomorrow;
            TodayHours.Text = FormatValue(schedule, today); TomorrowHours.Text = FormatValue(schedule, tomorrow);
            schedule.TryGetValue(today, out var value);
            StatusText.Text = !schedule.ContainsKey(today) ? "Немає даних на сьогодні" : string.IsNullOrWhiteSpace(value) ? "Години не зазначено" : value.Contains("Очікується", StringComparison.OrdinalIgnoreCase) ? "Графік очікується" : "Графік на сьогодні";
            hasData = true; lastSuccess = DateTime.Now;
            var pageText = WebUtility.HtmlDecode(Regex.Replace(html, @"<[^>]*>", " "));
            var published = Regex.Match(pageText, @"Оновлено:\s*(\d{2}\.\d{2}\.\d{4}\s+\d{2}:\d{2})", RegexOptions.IgnoreCase);
            UpdatedText.Text = $"Перевірено: {lastSuccess:dd.MM.yyyy HH:mm} • автооновлення 15 хв" + (published.Success ? "\nОновлено на сайті: " + published.Groups[1].Value : "");
        } catch { trayStale = true; UpdateTrayTip(); StatusText.Text = "Не вдалося оновити"; if (!hasData) TodayHours.Text = TomorrowHours.Text = "Немає даних"; UpdatedText.Text = hasData ? $"Дані можуть бути неактуальні • останній успіх {lastSuccess:dd.MM HH:mm}" : "Не вдалося отримати або розпізнати дані"; } finally { loading = false; }
    }
    private static string FormatValue(Dictionary<string, string> data, string date) => data.TryGetValue(date, out var value) ? (string.IsNullOrWhiteSpace(value) ? "Години не вказані на сайті" : value) : "Немає даних на цю дату";
    private static string Clean(string html) { var s = Regex.Replace(html, @"<br\s*/?>", ", ", RegexOptions.IgnoreCase); s = WebUtility.HtmlDecode(Regex.Replace(s, @"<[^>]*>", " ")); return Regex.Replace(s, @"\s+", " ").Trim(' ', ','); }
    private static Dictionary<string, string> ParseSchedule(string html, string queue) {
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
        foreach (Match table in Regex.Matches(html, @"<table\b[^>]*>.*?</table>", options)) {
            if (!Regex.IsMatch(table.Value, @">" + Regex.Escape(queue) + @"\s*</t[dh]>", options)) continue;
            var result = new Dictionary<string, string>(); int index = -1;
            foreach (Match row in Regex.Matches(table.Value, @"<tr\b[^>]*>.*?</tr>", options)) {
                var cells = Regex.Matches(row.Value, @"<t[dh]\b[^>]*>(.*?)</t[dh]>", options).Cast<Match>().Select(m => Clean(m.Groups[1].Value)).ToArray();
                if (index < 0) { index = Array.IndexOf(cells, queue); continue; }
                if (cells.Length > index && Regex.IsMatch(cells[0], @"^\d{2}\.\d{2}\.\d{4}$")) result[cells[0]] = cells[index];
            }
            if (index >= 0 && result.Count > 0) return result;
        }
        throw new InvalidOperationException("Таблицю черги не знайдено");
    }
    private Dictionary<string, string>? traySchedule;
    private bool trayStale;
    private void UpdateTrayTip()
    {
        var label = $"Світло • черга {SelectedQueue}";
        if (traySchedule == null) { tray.Text = label + (trayStale ? "\nНе вдалося завантажити" : "\nЗавантаження..."); return; }
        var now = DateTime.Now;
        DateTime? bestStart = null, bestEnd = null;
        foreach (var item in traySchedule) {
            if (!DateTime.TryParseExact(item.Key, "dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var day)) continue;
            foreach (Match match in Regex.Matches(item.Value, @"(?<!\d)(\d{1,2}):(\d{2})\s*[-–—]\s*(\d{1,2}):(\d{2})(?!\d)")) {
                var sh = int.Parse(match.Groups[1].Value); var sm = int.Parse(match.Groups[2].Value);
                var eh = int.Parse(match.Groups[3].Value); var em = int.Parse(match.Groups[4].Value);
                if (sh > 23 || sm > 59 || eh > 24 || em > 59 || (eh == 24 && em != 0)) continue;
                var start = day.AddHours(sh).AddMinutes(sm);
                var end = day.AddHours(eh).AddMinutes(em);
                if (end <= start) end = end.AddDays(1);
                if (end <= now || (bestStart.HasValue && start >= bestStart.Value)) continue;
                bestStart = start; bestEnd = end;
                } } var status = bestStart.HasValue ? (bestStart.Value <= now ? $"Відключення до {bestEnd!.Value:HH:mm}" : $"Відключення {bestStart.Value:dd.MM HH:mm}–{bestEnd!.Value:HH:mm}") : "Час відключення не вказаний"; tray.Text = label + "\n" + status + (trayStale ? "\nДані можуть бути неактуальні" : ""); } }