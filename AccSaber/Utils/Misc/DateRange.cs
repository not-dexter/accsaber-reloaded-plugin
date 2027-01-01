using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AccSaber.Utils.Misc.Thresholds;

namespace AccSaber.Utils.Misc
{
    public record DateRange
    {
        public DateTime Start { get; init; }
        public DateTime End { get; init; }

        public DateRange(DateTime start, DateTime end)
        {
            Start = start;
            End = end;
        }

        public DateRange(DateTime date) : this(date, date) { }

        public DateRange() : this(DateTime.MinValue, DateTime.MinValue) { }

        public DateRange(DateTime? start, DateTime? end)
        {
            bool startNotNull = start is not null;
            bool endNotNull = end is not null;

            if (!startNotNull && !endNotNull)
            {
                Start = DateTime.MinValue;
                End = DateTime.MinValue;
                return;
            }

            if (startNotNull && endNotNull)
            {
                Start = start!.Value;
                End = end!.Value;
                return;
            }

            if (startNotNull)
            {
                Start = start!.Value;
                End = DateTime.MinValue;
            }
            else
            {
                Start = DateTime.MinValue;
                End = end!.Value;
            }
        }

        public DateRange(string date)
        {
            (DateTime start, DateTime end) = ParseDateString(date);

            Start = start;
            End = end;
        }

        private (DateTime start, DateTime end) ParseDateString(string date)
        {
            const string regexPattern = @"\s*to\s*";

            if (Regex.IsMatch(date, regexPattern))
            {
                string[] parts = Regex.Split(date, regexPattern);
                DateTime start = ParseSingleDateString(parts[0]);
                DateTime end = ParseSingleDateString(parts[1]);
                return (start, end);
            }

            DateTime singleDate = ParseSingleDateString(date);
            return (singleDate, singleDate);
        }

        private DateTime ParseSingleDateString(string date)
        {
            // Normal date format
            if (DateTime.TryParse(date, out DateTime parsedDate))
            {
                return parsedDate;
            }

            // dd/mm/yyyy or any delimiter, or d/m/yy or dd/m/yy, etc
            // optionally, time can be included. ex: 1/2/26 4:34pm
            Match m = Regex.Match(date, @"^\s*(\d{1,2}).(\d{1,2}).(\d{2,4})(?:\s+(\d{1,2}):(\d{1,2})(?::(\d{1,2}))?)?(?:\s*([ampAMP]{2}))?\s*$");
            if (m.Success)
            {
                try
                {
                    int day = int.Parse(m.Groups[1].Value);
                    int month = int.Parse(m.Groups[2].Value);
                    int year = int.Parse(m.Groups[3].Value);

                    if (year < 100 && m.Groups[3].Value.Length == 2)
                        year += 2000;

                    if (month > 12 && day <= 12)
                    {
                        Plugin.Log.Warn($"For some reason the day and month are swapped on the date \"{date}\".");
                        (month, day) = (day, month);
                    }

                    if (m.Groups[4].Success && m.Groups[5].Success)
                    {
                        int hour = int.Parse(m.Groups[4].Value);
                        int minute = int.Parse(m.Groups[5].Value);
                        int second = m.Groups[6].Success ? int.Parse(m.Groups[6].Value) : 0;

                        if (hour is <= 12 and > 0 && m.Groups[7].Success)
                        {
                            string timePeriod = m.Groups[7].Value;
                            if (timePeriod.Equals("PM", StringComparison.OrdinalIgnoreCase))
                                hour += 12;
                        }

                        return new(year, month, day, hour, minute, second);
                    }
                    else
                        return new(year, month, day);
                }
                catch (Exception e)
                {
                    Plugin.Log.Error("Error parsing DateRange!\n" + e);
                    return DateTime.MinValue;
                }
            }

            return DateTime.MinValue;
        }

        public ThresholdList<DateTime> ToThreshold()
        {
            IEnumerable<Threshold<DateTime>> List()
            {
                if (!Start.Equals(DateTime.MinValue))
                    yield return new(Start, ComparisonType.GTE);
                if (!End.Equals(DateTime.MinValue))
                    yield return new(End, ComparisonType.LTE);
            }

            return [.. List()];
        }

        public override string ToString() => Start.Equals(End) ? Start.ToString() : $"{Start:d} to {End:d}";
    }
}
