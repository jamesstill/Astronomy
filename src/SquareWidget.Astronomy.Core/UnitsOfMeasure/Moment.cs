using ASCOM.Tools;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    /// <summary>
    /// A moment is a specific point in time down to the optional millisecond.
    /// </summary>
    /// <remarks>
    /// The Moment struct uses the proleptic Gregorian calendar and astronomical year numbering,
    /// essentially extending the Gregorian calendar backward to dates preceding its official
    /// introduction. Constructor date components are interpreted as Gregorian. For historical
    /// Julian-calendar dates, use <see cref="FromJulianCalendar"/>; for example, 5 February 1570
    /// Julian is represented as 15 February 1570 Gregorian.
    ///
    /// Calculators assume that the passed in date is universal time.
    /// </remarks>
    public readonly struct Moment : IEquatable<Moment>
    {
        public int Year { get; }
        public int Month { get; }
        public int Day { get; }
        public int Hour { get; }
        public int Minute { get; }
        public int Second { get; }
        public int Millisecond { get; }

        public Moment(DateTime dt)
        {
            Year = dt.Year;
            Month = dt.Month;
            Day = dt.Day;
            Hour = dt.Hour;
            Minute = dt.Minute;
            Second = dt.Second;
            Millisecond = dt.Millisecond;
        }

        /// <summary>
        /// Creates a Moment with known values down to the millisecond.
        /// </summary>
        public Moment(int year, int month, int day, int hour, int minute, int second = 0, int millisecond = 0)
        {
            Year = year;
            Month = month;
            Day = day;
            Hour = hour;
            Minute = minute;
            Second = second;
            Millisecond = millisecond;
        }

        /// <summary>
        /// Creates a Moment with known values using a fraction to represent the day
        /// of the month as well as the hour, minute, second, and millisecond component.
        /// For example, 4.812 is the 4th day at 19:29 (7:29 PM).
        /// </summary>
        public Moment(int year, int month, double day)
        {
            if (double.IsNaN(day))
            {
                throw new ArgumentException("day must be a valid value.", nameof(day));
            }

            Year = year;
            Month = month;

            // Round the TimeSpan directly so small milliseconds aren't inflated
            // and 59.999s rollovers cascade cleanly into Minute/Hour/Day.
            var ts = TimeSpan.FromSeconds(Math.Round(TimeSpan.FromDays(day).TotalSeconds));
            Day = ts.Days;
            Hour = ts.Hours;
            Minute = ts.Minutes;
            Second = ts.Seconds;
            Millisecond = 0;
        }

        /// <summary>
        /// Creates a Moment from a Julian Day (JD), using the proleptic Gregorian calendar.
        /// </summary>
        public Moment(double julianDay)
        {
            if (double.IsNaN(julianDay))
            {
                throw new ArgumentException("Julian Day must be a valid value.", nameof(julianDay));
            }
            if (double.IsInfinity(julianDay))
            {
                throw new ArgumentOutOfRangeException(nameof(julianDay), "Julian Day must be finite.");
            }

            int year = 0;
            int month = 0;
            int day = 0;
            double fraction = 0;
            if (Sofa.Jd2cal(julianDay, 0, ref year, ref month, ref day, ref fraction) != 0 || year < -4799)
            {
                throw new ArgumentOutOfRangeException(nameof(julianDay), "Julian Day is outside the supported calendar range.");
            }

            long milliseconds = (long)Math.Round(fraction * 86400000.0);
            if (milliseconds == 86400000)
            {
                if (Sofa.Jd2cal(julianDay, 1.0 / 86400000.0, ref year, ref month, ref day, ref fraction) != 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(julianDay), "Julian Day is outside the supported calendar range.");
                }
                milliseconds = 0;
            }

            TimeSpan time = TimeSpan.FromMilliseconds(milliseconds);
            Year = year;
            Month = month;
            Day = day;
            Hour = time.Hours;
            Minute = time.Minutes;
            Second = time.Seconds;
            Millisecond = time.Milliseconds;
        }

        /// <summary>
        /// Creates a <see cref="Moment"/> from a historical Julian-calendar date
        /// (for example, pre-1582 observations or Meeus test cases). The returned 
        /// <see cref="Moment"/> stores the equivalent proleptic Gregorian date.
        /// </summary>
        /// <remarks>
        /// For example, 5 February 1570 Julian is equivalent to 15 February 1570 Gregorian.
        /// Moment.FromJulianCalendar(1570, 2, 5) will return a <see cref="Moment"/> with 
        /// Year=1570, Month=2, Day=15.
        /// </remarks>
        public static Moment FromJulianCalendar(
            int year, int month, int day, int hour = 0, int minute = 0, int second = 0, int millisecond = 0)
        {
            if (month < 1 || month > 12)
            {
                throw new ArgumentOutOfRangeException(nameof(month));
            }
            int daysInMonth = month switch
            {
                2 => year % 4 == 0 ? 29 : 28,
                4 or 6 or 9 or 11 => 30,
                _ => 31
            };
            if (day < 1 || day > daysInMonth)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }
            if (hour < 0 || hour > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(hour));
            }
            if (minute < 0 || minute > 59)
            {
                throw new ArgumentOutOfRangeException(nameof(minute));
            }
            if (second < 0 || second > 59)
            {
                throw new ArgumentOutOfRangeException(nameof(second));
            }
            if (millisecond < 0 || millisecond > 999)
            {
                throw new ArgumentOutOfRangeException(nameof(millisecond));
            }

            long y = month <= 2 ? (long)year - 1 : year;
            int m = month <= 2 ? month + 12 : month;
            double dayFrac = (hour + (minute / 60.0) + ((second + millisecond / 1000.0) / 3600.0)) / 24.0;

            double jd = Math.Floor(365.25 * (y + 4716))
                      + Math.Floor(30.6001 * (m + 1))
                      + day + dayFrac - 1524.5;

            return new Moment(jd);
        }

        public static Moment GetDefaultUtcNowMoment() => new Moment(DateTime.UtcNow);

        /// <summary>
        /// Adds hours to this UTC calendar moment.
        /// </summary>
        public Moment AddHours(double hours)
        {
            if (!double.IsFinite(hours))
            {
                throw new ArgumentOutOfRangeException(nameof(hours), "Hours must be finite.");
            }

            return AddDays(hours / 24.0);
        }

        /// <summary>
        /// Adds days to this UTC calendar moment.
        /// </summary>
        public Moment AddDays(double days)
        {
            if (!double.IsFinite(days))
            {
                throw new ArgumentOutOfRangeException(nameof(days), "Days must be finite.");
            }

            return new Moment(JDE + days);
        }

        /// <summary>
        /// Converts calendar date to decimal date.
        /// </summary>
        public double ToDecimalYear()
        {
            DateTime d = ToDateTime();
            double daysInYear = DateTime.IsLeapYear(Year) ? 366.0 : 365.0;
            double elapsedDays = (d.DayOfYear - 1) + (d.TimeOfDay.TotalSeconds / 86400.0);
            return Year + (elapsedDays / daysInYear);
        }

        public DateTime ToDateTime()
        {
            if (Year < 1 || Year > 9999)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Year),
                    $"Year {Year} cannot be represented as a System.DateTime (valid range: 1–9999).");
            }

            return new DateTime(Year, Month, Day, Hour, Minute, Second, Millisecond, DateTimeKind.Utc);
        }

        /// <summary>
        /// Converts this moment to an estimated Terrestrial Time (TT) moment by adding the
        /// library's year-based <c>DeltaT</c> offset (<c>TT - UT1</c>) to <see cref="JDE"/>.
        /// Because this relies on an annual <c>DeltaT</c> table lookup rather than full
        /// sub-daily Earth orientation/time-scale series, it is approximate and should not
        /// be used where high-precision timing is required.
        /// </summary>
        public Moment ToTerrestrialTime()
        {
            double deltaTDays = DeltaT.GetValue(Year).TotalDays;
            return new Moment(JDE + deltaTDays);
        }

        /// <summary>
        /// Returns the J2000.0 epoch moment at 12:00 TT.
        /// </summary>
        public static Moment GetJ2000Moment() => new(2000, 1, 1, 12, 0, 0);

        /// <summary>
        /// Splits a Julian Date into the two-part representation required by ASCOM SOFA methods.
        /// </summary>
        /// <param name="julianDate">The Julian Date to split.</param>
        /// <returns>
        /// A two-element array containing the integral Julian Date component followed by the fractional component.
        /// Adding the elements reconstructs the original Julian Date with improved precision in SOFA calculations.
        /// </returns>
        public static double[] SplitJulianDate(double julianDate)
        {
            double date1 = Math.Floor(julianDate);
            return new[] { date1, julianDate - date1 };
        }

        public double DayOfMonth =>
            Day + Hour / 24.0 + Minute / 1440.0 + (Second + Millisecond / 1000.0) / 86400.0;

        /// <summary>
        /// A Julian Day (JD) is a continuous count of days and fractions thereof
        /// starting at noon on 24 November -4713 in the proleptic Gregorian calendar.
        /// </summary>
        public double JDE
        {
            get
            {
                if (Hour < 0 || Hour > 23 || Minute < 0 || Minute > 59
                    || Second < 0 || Second > 59 || Millisecond < 0 || Millisecond > 999)
                {
                    throw new ArgumentOutOfRangeException(nameof(Hour), "Moment contains invalid time components.");
                }

                double mjdZero = 0;
                double mjd = 0;
                if (Sofa.Cal2jd(Year, Month, Day, ref mjdZero, ref mjd) != 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(Year), "Moment contains an invalid or unsupported Gregorian date.");
                }

                double fractionOfDay = (Hour + (Minute / 60.0) + ((Second + Millisecond / 1000.0) / 3600.0)) / 24.0;
                return mjdZero + mjd + fractionOfDay;
            }
        }

        /// <summary>
        /// Modified Julian Day which begins at Greenwich mean midnight.
        /// </summary>
        public double MJD => JDE - 2400000.5;

        /// <summary>
        /// Time T is measured in Julian centuries of 36525 ephemeris days from the epoch J2000.0.
        /// Note: the VSOP planetary theory uses Julian millennia (365250) instead of centuries.
        /// </summary>
        public double T => (JDE - Constants.J2000) / 36525.0;

        /// <summary>
        /// Day D is the number of days (and decimals thereof) from the epoch J2000.0.
        /// </summary>
        public double DayD => JDE - Constants.J2000;

        /// <summary>
        /// Given a TimeSpan with a Second value like 23 and a Millisecond value like 999
        /// return rounded value where 23.999 == 24 or 23.499 == 23.
        /// </summary>
        public static int ToRoundedSeconds(TimeSpan ts)
        {
            return (int)Math.Round(ts.Seconds + (ts.Milliseconds / 1000.0));
        }

        public bool Equals(Moment other) =>
            Year == other.Year
            && Month == other.Month
            && Day == other.Day
            && Hour == other.Hour
            && Minute == other.Minute
            && Second == other.Second
            && Millisecond == other.Millisecond;

        public override bool Equals([NotNullWhen(true)] object? obj) =>
            obj is Moment other && Equals(other);

        public override string ToString()
        {
            string yearStr = Year < 0
                ? $"-{Math.Abs(Year):D4}"
                : $"{Year:D4}";

            return string.Create(
                CultureInfo.InvariantCulture,
                $"{yearStr}-{Month:D2}-{Day:D2} {Hour:D2}:{Minute:D2}:{Second:D2}.{Millisecond:D3}Z");
        }

        public static bool operator ==(Moment m1, Moment m2) => m1.Equals(m2);

        public static bool operator !=(Moment m1, Moment m2) => !m1.Equals(m2);

        public override int GetHashCode() =>
            HashCode.Combine(Year, Month, Day, Hour, Minute, Second, Millisecond);
    }
}