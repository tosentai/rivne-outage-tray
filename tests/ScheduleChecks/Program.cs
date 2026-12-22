using Svitlo;

const string html = """
    <table><tr><th>Дата</th><th>5.1</th><th><strong>5.2</strong></th></tr>
    <tr><td>22.12.2026</td><td></td><td>22:00–02:00<br>09:00–10:00</td></tr>
    <tr><td>23.12.2026</td><td></td><td>21:00–24:00</td></tr></table>
    """;
var schedule = OutageSchedule.Parse(html, "5.2");
var day = new DateTime(2026, 12, 22);
Check(OutageSchedule.Parse(html, "5.1")["22.12.2026"] == "", "Empty cell");
Check(OutageSchedule.FindInterval(schedule, day)?.Start == day.AddHours(9), "Chronological order");
Check(OutageSchedule.FindInterval(schedule, day.AddHours(22))?.End == day.AddHours(26), "Start boundary");
Check(OutageSchedule.FindInterval(schedule, day.AddHours(25))?.Start == day.AddHours(22), "After midnight");
Check(OutageSchedule.FindInterval(schedule, day.AddHours(26))?.End == day.AddDays(2), "End boundary and 24:00");
Check(OutageSchedule.FindInterval(schedule, day.AddDays(2)) == null, "Expired schedule");
Console.WriteLine("All six schedule checks passed.");

static void Check(bool condition, string scenario)
{
    if (!condition) throw new InvalidOperationException(scenario);
}
