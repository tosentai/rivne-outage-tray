using System.Windows.Controls;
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
public partial class MainWindow : Window
{
    private const string Url = "https://www.roe.vsei.ua/disconnections/";
    private readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly Forms.NotifyIcon tray;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMinutes(15) };
    private bool exiting;
    private bool loading;
    private bool hasData;
    private DateTime lastSuccess;
    public MainWindow()
    {
        InitializeComponent();
        InitializeLiquidGlass();
        InitializeTheme();
        InitializeAutoStart();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Svitlo/1.0");
        tray = new Forms.NotifyIcon { Icon = Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? Drawing.SystemIcons.Information, Text = "Світло · черга 5.2", Visible = true };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Відкрити", null, (_, _) => OpenWindow());
        menu.Items.Add("Оновити", null, async (_, _) => await RefreshAsync());
        menu.Items.Add("Вийти", null, (_, _) => { exiting = true; Close(); });
        tray.ContextMenuStrip = menu;
        tray.MouseDown += (_, _) => trayAnchor = Forms.Cursor.Position;
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenWindow(); };
        SourceInitialized += (_, _) => PositionPanel();
        SizeChanged += (_, _) => { if (IsVisible) PositionPanel(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape && !QueueBox.IsDropDownOpen)
            {
                Hide();
                e.Handled = true;
            }
        };
        Deactivated += (_, _) => Hide();
        var tipTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) }; tipTimer.Tick += (_, _) => UpdateScheduleDisplay(); Closed += (_, _) => tipTimer.Stop(); tipTimer.Start();
        Closing += OnClosing;
        Loaded += async (_, _) => await RefreshAsync();
        timer.Tick += async (_, _) => await RefreshAsync();
        timer.Start();
        QueueBox.ItemsSource = Enumerable.Range(1, 6).SelectMany(n => new[] { $"{n}.1", $"{n}.2" }).ToArray();
        QueueBox.SelectedItem = LoadQueue();
        ApplyQueueLabel();
    }
    private void OpenWindow()
    {
        PositionPanel();
        Show();
        Activate();
    }
    private void OnClosing(object? sender, CancelEventArgs e) { if (!exiting) { e.Cancel = true; Hide(); } else { timer.Stop(); tray.Visible = false; tray.Dispose(); client.Dispose(); } }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();
    private void Source_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo(Url) { UseShellExecute = true });
    private string SelectedQueue => QueueBox.SelectedItem as string ?? "5.2";
    private static string SettingsPath => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Svitlo", "queue.txt");
    private static string LoadQueue() { try { var q = System.IO.File.ReadAllText(SettingsPath).Trim(); return Regex.IsMatch(q, @"^[1-6]\.[12]$") ? q : "5.2"; } catch { return "5.2"; } }
    private static void SaveQueue(string q) { try { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SettingsPath)!); System.IO.File.WriteAllText(SettingsPath, q); } catch { } }
    private void ApplyQueueLabel() { QueueCaption.Text = "Плановий графік"; Title = $"Світло · Черга {SelectedQueue}"; TodayTimeline.Visibility = TomorrowTimeline.Visibility = Visibility.Collapsed;
        TodayChips.Children.Clear(); TomorrowChips.Children.Clear();
        TodayHours.Visibility = TomorrowHours.Visibility = Visibility.Visible;
        TodayDate.Text = TomorrowDate.Text = "";
        HeroDetail.Text = "Рівнеобленерго";
        traySchedule = null; trayStale = false; UpdateScheduleDisplay(); }
    private async void Queue_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e) { if (!IsLoaded) return; SaveQueue(SelectedQueue); ApplyQueueLabel(); hasData = false; TodayHours.Text = TomorrowHours.Text = "Завантаження…"; StatusText.Text = "Завантажуємо графік…"; await RefreshAsync(); }
    private async Task RefreshAsync()
    {
        if (loading) return;
        loading = true;
        UpdatedText.Text = "Оновлюємо графік…";
        try
        {
            using var response = await client.GetAsync(Url);
            response.EnsureSuccessStatusCode();
            var html = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync());
            var schedule = OutageSchedule.Parse(html, SelectedQueue);
            traySchedule = schedule; trayStale = false; UpdateScheduleDisplay();
            hasData = true; lastSuccess = KyivNow;
            var pageText = WebUtility.HtmlDecode(Regex.Replace(html, @"<[^>]*>", " "));
            var published = Regex.Match(pageText, @"Оновлено:\s*(\d{2}\.\d{2}\.\d{4}\s+\d{2}:\d{2})", RegexOptions.IgnoreCase);
            UpdatedText.Text = $"Отримано {lastSuccess:dd.MM HH:mm} · київський час" + (published.Success ? "\nОновлено на сайті: " + published.Groups[1].Value : "");
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or InvalidOperationException)
        {
            trayStale = true;
            UpdateScheduleDisplay();
            if (!hasData)
            {
                StatusText.Text = "Не вдалося оновити";
                TodayHours.Text = TomorrowHours.Text = "Немає даних";
            }
            UpdatedText.Text = hasData
                ? $"Дані можуть бути неактуальні • останній успіх {lastSuccess:dd.MM HH:mm}"
                : "Не вдалося отримати або розпізнати дані";
        }
        finally { loading = false; }
    }
    private static string FormatValue(Dictionary<string, string> data, string date) => data.TryGetValue(date, out var value) ? (string.IsNullOrWhiteSpace(value) ? "Години не вказані на сайті" : value) : "Немає даних на цю дату";
    private Dictionary<string, string>? traySchedule;
    private bool trayStale;
    private void UpdateScheduleDisplay()
    {
        var label = $"Світло • черга {SelectedQueue}";
        if (traySchedule == null) { tray.Text = label + (trayStale ? "\nНе вдалося завантажити" : "\nЗавантаження..."); return; }
        var now = KyivNow;
        var interval = OutageSchedule.FindInterval(traySchedule, now);
        var status = interval switch
        {
            { } active when active.Start <= now => $"Відключення до {active.End:HH:mm}",
            { } next => $"Відключення {next.Start:dd.MM} о {next.Start:HH:mm}",
            _ => "Час відключення не вказано"
        };
        var today = now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var tomorrow = now.AddDays(1).ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

        TodayHours.Text = FormatValue(traySchedule, today);
        TomorrowHours.Text = FormatValue(traySchedule, tomorrow);
        if (interval == null)
            status = traySchedule.TryGetValue(today, out var hours) && hours.Contains("Очікується", StringComparison.OrdinalIgnoreCase)
                ? "Графік очікується" : "Час відключення не вказано";
        QueueCaption.Text = interval is { } current
            ? current.Start <= now ? "◷   Поточне відключення" : "◷   Наступне відключення"
            : "Плановий графік";
        StatusText.FontSize = interval.HasValue ? 34 : 22;
        StatusText.Text = interval is { } slot ? $"{slot.Start:HH:mm}–{slot.End:HH:mm}" : status;
        HeroDetail.Text = interval is { } dated ? $"{DayLabel(dated.Start)} · плановий графік" : "Рівнеобленерго";
        TodayDate.Text = DayLabel(now);
        TomorrowDate.Text = DayLabel(now.AddDays(1));
        DrawDay(now.Date, now, TodayTimeline, TodayTrack, TodayChips, TodayHours);
        DrawDay(now.Date.AddDays(1), now, TomorrowTimeline, TomorrowTrack, TomorrowChips, TomorrowHours);
        tray.Text = label + "\n" + status + (trayStale ? "\nДані можуть бути неактуальні" : "");
    }

    private static DateTime KyivNow => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "FLE Standard Time");
    private static string DayLabel(DateTime day) => day.ToString("d MMMM", CultureInfo.GetCultureInfo("uk-UA"));

    private void Options_Click(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        button.ContextMenu.IsOpen = true;
    }

    private void DrawDay(DateTime day, DateTime now, StackPanel timeline, Canvas track, WrapPanel chips, TextBlock hours)
    {
        var intervals = OutageSchedule.Intervals(traySchedule!)
            .Where(i => i.Start < day.AddDays(1) && i.End > day)
            .OrderBy(i => i.Start).ToList();
        track.Children.Clear();
        chips.Children.Clear();
        timeline.Visibility = intervals.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        hours.Visibility = Visibility.Visible;
        if (intervals.Count == 0) return;
        // Preserve any source annotations alongside the interpreted intervals.
        if (!Regex.IsMatch(hours.Text, @"[\p{L}]"))
            hours.Visibility = Visibility.Collapsed;
        AddBar(track, 0, track.Width, "Glass");
        foreach (var interval in intervals)
        {
            var start = Math.Max(0, (interval.Start - day).TotalDays);
            var end = Math.Min(1, (interval.End - day).TotalDays);
            AddBar(track, start * track.Width, (end - start) * track.Width, "AccentText");
            var text = new TextBlock { Text = $"{day.AddDays(start):HH:mm}–" + (end == 1 ? "24:00" : interval.End.ToString("HH:mm")), FontWeight = FontWeights.SemiBold };
            var chip = new Border { Child = text, CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(0, 4, 6, 0) };
            chip.SetResourceReference(Border.BackgroundProperty, "Glass");
            chips.Children.Add(chip);
        }
        foreach (int hour in new[] { 6, 12, 18 })
        {
            var tick = AddBar(track, track.Width * hour / 24 - 0.5, 1, "PrimaryText");
            tick.Height = 4;
            tick.Opacity = 0.6;
            Canvas.SetBottom(tick, 0);
        }
        if (day == now.Date)
        {
            const double markerWidth = 2;
            double center = now.TimeOfDay.TotalDays * track.Width;
            double left = Math.Clamp(center - markerWidth / 2, 0, track.Width - markerWidth);
            nowMarkerFraction = (left + markerWidth / 2) / track.Width;
            NowCaption.Text = $"Зараз {now:HH:mm}";
            PositionNowCaption();
            AddBar(track, left, markerWidth, "PrimaryText").ToolTip = $"Зараз {now:HH:mm} · київський час";
        }
    }

    private double nowMarkerFraction;

    private void NowCaptionTrack_SizeChanged(object sender, SizeChangedEventArgs e) => PositionNowCaption();

    private void PositionNowCaption()
    {
        double width = NowCaptionTrack.ActualWidth;
        NowBadge.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double badgeWidth = NowBadge.DesiredSize.Width;
        double center = width * nowMarkerFraction;
        Canvas.SetLeft(NowBadge, Math.Clamp(center - badgeWidth / 2, 0, Math.Max(0, width - badgeWidth)));
        Canvas.SetLeft(NowPointer, center - 3);
    }

    private static Border AddBar(Canvas track, double left, double width, string brush)
    {
        var bar = new Border { Width = width, Height = track.Height, CornerRadius = new CornerRadius(6) };
        bar.SetResourceReference(Border.BackgroundProperty, brush);
        Canvas.SetLeft(bar, left);
        track.Children.Add(bar);
        return bar;
    }
}
