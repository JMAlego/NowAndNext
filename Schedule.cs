using System.Globalization;
using Microsoft.Office.Interop.Outlook;

namespace NowAndNext
{
    internal class Event
    {
        public DateTime StartTime { get; }
        public DateTime EndTime { get; }
        public string Subject { get; }
        public Color Color { get; }

        public Event(DateTime StartTime, DateTime EndTime, string Subject, Color Color)
        {
            this.StartTime = StartTime;
            this.EndTime = EndTime;
            this.Subject = Subject;
            this.Color = Color;
        }
    }

    internal class Schedule
    {
        private static readonly ISet<OlResponseStatus> IGNORED_STATUSES = new HashSet<OlResponseStatus>() { OlResponseStatus.olResponseDeclined, OlResponseStatus.olResponseTentative };

        private static readonly List<Color> EVENT_COLORS = new() { Color.LightCoral, Color.LightSteelBlue, Color.LightPink, Color.MediumPurple };

        private static Items? GetDefaultFolderItems(NameSpace mapiNamespace)
        {
            MAPIFolder? calendar = mapiNamespace.GetDefaultFolder(OlDefaultFolders.olFolderCalendar);
            if (calendar is null)
                return null;

            return calendar.Items;
        }

        private static long GetCursorTime()
        {
            return DateTime.Now.Ticks;
        }

        private static IEnumerable<Event> GetCalendarEntriesForPeriod(DateTime periodStart)
        {
            return GetCalendarEntriesForPeriod(periodStart, TimeSpan.FromDays(1));
        }

        private static IEnumerable<Event> GetCalendarEntriesForPeriod(DateTime periodStart, TimeSpan period)
        {
            if (period < TimeSpan.FromDays(1))
                period = TimeSpan.FromDays(1);

            Microsoft.Office.Interop.Outlook.Application application = new();
            NameSpace? mapiNamespace = application.Application.GetNamespace("MAPI");
            if (mapiNamespace is null)
                yield break;

            Items? appointments = GetDefaultFolderItems(mapiNamespace);

            if (appointments is null)
                yield break;

            appointments.Sort("[Start]");
            appointments.IncludeRecurrences = true;

            DateTime periodEnd = periodStart.Add(period);

            string periodStartString = periodStart.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern);
            string periodEndString = periodEnd.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern);

            Items restrictedAppointments = appointments.Restrict($"[Start] >= '{periodStartString}' AND [Start] < '{periodEndString}'");

            int colorIndex = 0;
            foreach (var item in restrictedAppointments)
            {
                if (item is not AppointmentItem appointmentItem)
                    continue;

                if (IGNORED_STATUSES.Contains(appointmentItem.ResponseStatus))
                    continue;

                yield return new Event(appointmentItem.Start, appointmentItem.Start.AddMinutes(appointmentItem.Duration), appointmentItem.Subject, EVENT_COLORS[colorIndex++ % EVENT_COLORS.Count]);
            }
        }

        public static IEnumerable<Event> GetOngoingEvents()
        {
            IEnumerable<Event> events = GetCalendarEntriesForPeriod(DateTime.Today);
            foreach (Event entry in events)
            {
                TimeSpan minutesToStart = entry.StartTime.Subtract(DateTime.Now);
                TimeSpan minutesToEnd = entry.EndTime.Subtract(DateTime.Now);

                if (minutesToStart < TimeSpan.Zero && minutesToEnd > TimeSpan.Zero)
                    yield return entry;
            }
        }

        public static IEnumerable<Event> GetUpcomingEvents()
        {
            IEnumerable<Event> events = GetCalendarEntriesForPeriod(DateTime.Today);
            foreach (Event entry in events)
            {
                TimeSpan minutesToStart = entry.StartTime.Subtract(DateTime.Now);

                if (minutesToStart < TimeSpan.FromMinutes(60) && minutesToStart > TimeSpan.Zero)
                    yield return entry;
            }
        }
    }
}
