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

        private static readonly Color DEFAULT_COLOR = Color.Gray;

        private static Color GetCategoryColor(NameSpace? mapiNamespace, string? categories)
        {
            string? first = categories?.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            if (first is null || mapiNamespace is null)
                return DEFAULT_COLOR;

            try
            {
                return mapiNamespace.Categories[first].Color switch
                {
                    OlCategoryColor.olCategoryColorRed => Color.FromArgb(0xE7, 0x48, 0x56),
                    OlCategoryColor.olCategoryColorOrange => Color.FromArgb(0xF7, 0x63, 0x0C),
                    OlCategoryColor.olCategoryColorPeach => Color.FromArgb(0xFF, 0xB9, 0x8C),
                    OlCategoryColor.olCategoryColorYellow => Color.FromArgb(0xFF, 0xC8, 0x3D),
                    OlCategoryColor.olCategoryColorGreen => Color.FromArgb(0x10, 0x89, 0x3E),
                    OlCategoryColor.olCategoryColorTeal => Color.FromArgb(0x00, 0x9E, 0x9E),
                    OlCategoryColor.olCategoryColorOlive => Color.FromArgb(0x84, 0x86, 0x3B),
                    OlCategoryColor.olCategoryColorBlue => Color.FromArgb(0x00, 0x78, 0xD4),
                    OlCategoryColor.olCategoryColorPurple => Color.FromArgb(0x88, 0x17, 0x98),
                    OlCategoryColor.olCategoryColorMaroon => Color.FromArgb(0x8E, 0x2B, 0x3B),
                    OlCategoryColor.olCategoryColorSteel => Color.FromArgb(0x69, 0x79, 0x7E),
                    OlCategoryColor.olCategoryColorDarkSteel => Color.FromArgb(0x4C, 0x5A, 0x5F),
                    OlCategoryColor.olCategoryColorGray => Color.FromArgb(0xA0, 0xA0, 0xA0),
                    OlCategoryColor.olCategoryColorDarkGray => Color.FromArgb(0x60, 0x60, 0x60),
                    OlCategoryColor.olCategoryColorBlack => Color.Black,
                    _ => DEFAULT_COLOR,
                };
            }
            catch (System.Exception)
            {
                return DEFAULT_COLOR;
            }
        }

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

            foreach (var item in restrictedAppointments)
            {
                if (item is not AppointmentItem appointmentItem)
                    continue;

                if (IGNORED_STATUSES.Contains(appointmentItem.ResponseStatus))
                    continue;

                yield return new Event(appointmentItem.Start, appointmentItem.Start.AddMinutes(appointmentItem.Duration), appointmentItem.Subject, GetCategoryColor(mapiNamespace, appointmentItem.Categories));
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
