using System.Net;
using System.Text.RegularExpressions;

namespace Svitlo;

internal static class OutageSchedule
{
    private static string Clean(string html) { var s = Regex.Replace(html, @"<br\s*/?>", ", ", RegexOptions.IgnoreCase); s = WebUtility.HtmlDecode(Regex.Replace(s, @"<[^>]*>", " ")); return Regex.Replace(s, @"\s+", " ").Trim(' ', ','); }
    internal static Dictionary<string, string> Parse(string html, string queue)
    {
        const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.Singleline;
        foreach (Match table in Regex.Matches(html, @"<table\b[^>]*>.*?</table>", options))
        {
            var result = new Dictionary<string, string>(); int index = -1;
            foreach (Match row in Regex.Matches(table.Value, @"<tr\b[^>]*>.*?</tr>", options))
            {
                var cells = Regex.Matches(row.Value, @"<t[dh]\b[^>]*>(.*?)</t[dh]>", options).Cast<Match>().Select(m => Clean(m.Groups[1].Value)).ToArray();
                if (index < 0) { index = Array.IndexOf(cells, queue); continue; }
                if (cells.Length > index && Regex.IsMatch(cells[0], @"^\d{2}\.\d{2}\.\d{4}$")) result[cells[0]] = cells[index];
            }
            if (index >= 0 && result.Count > 0) return result;
        }
        throw new InvalidOperationException("Таблицю черги не знайдено");
    }
    internal static (DateTime Start, DateTime End)? FindInterval(Dictionary<string, string> schedule, DateTime now)
    {
        return Intervals(schedule)
            .Where(interval => interval.End > now)
            .OrderBy(interval => interval.Start)
            .Select(interval => ((DateTime Start, DateTime End)?)interval)
            .FirstOrDefault();
    }

    internal static IEnumerable<(DateTime Start, DateTime End)> Intervals(Dictionary<string, string> schedule)
    {
        foreach (var item in schedule)
        {
            if (!DateTime.TryParseExact(item.Key, "dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var day)) continue;
            foreach (Match match in Regex.Matches(item.Value, @"(?<!\d)(\d{1,2}):(\d{2})\s*[-–—]\s*(\d{1,2}):(\d{2})(?!\d)"))
            {
                var sh = int.Parse(match.Groups[1].Value); var sm = int.Parse(match.Groups[2].Value);
                var eh = int.Parse(match.Groups[3].Value); var em = int.Parse(match.Groups[4].Value);
                if (sh > 23 || sm > 59 || eh > 24 || em > 59 || (eh == 24 && em != 0)) continue;
                var start = day.AddHours(sh).AddMinutes(sm);
                var end = day.AddHours(eh).AddMinutes(em);
                if (end <= start) end = end.AddDays(1);
                yield return (start, end);
            }
        }
    }
}
