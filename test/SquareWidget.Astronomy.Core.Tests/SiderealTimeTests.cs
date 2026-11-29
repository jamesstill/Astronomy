using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class SiderealTimeTests
    {
        [Fact]
        public void Test_Greenwich_Mean_Sidereal_Time_1987_Apr_10()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(1987, 4, 10);
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);
            Degrees d = st.GreenwichMean;
            RightAscension gmst = new(d);

            Assert.Equal(2446895.5, moment.JDE, tolerance);
            Assert.Equal(-0.127296, moment.T, tolerance);
            Assert.Equal(197.69320889531198, st.GreenwichMean, tolerance);
            Assert.Equal(197.69224544367955, st.GreenwichApparent, tolerance);
            Assert.Equal(13, gmst.Hours);
            Assert.Equal(10, gmst.Minutes);
            Assert.Equal(46.370134874876356, gmst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Greenwich_Mean_Sidereal_Time_1987_Apr_10_19_21_00()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(1987, 4, 10, 19, 21, 0);
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);
            Degrees d = st.GreenwichMean;
            RightAscension gmst = new(d);

            Assert.Equal(2446896.306249, moment.JDE, tolerance);
            Assert.Equal(-0.127296, moment.T, tolerance);
            Assert.Equal(128.73788704689696, st.GreenwichMean, tolerance);
            Assert.Equal(128.73690340259841, st.GreenwichApparent, tolerance);
            Assert.Equal(8, gmst.Hours);
            Assert.Equal(34, gmst.Minutes);
            Assert.Equal(57.092891255268654, gmst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Local_Sidereal_Time_2024_Feb_19()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 2, 19, 2, 0, 0); // UTC
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);

            RightAscension gmst = new(st.GreenwichMean);

            SexagesimalAngle L = new(-123, 15, 43.34); // longitude in Corvallis, OR
            RightAscension lst = st.ToLocalMean(L);   // local mean sidereal time on the date (PST -8 offset)

            Assert.Equal(2460359.583333, moment.JDE, tolerance);
            Assert.Equal(178.5315, gmst.ToDegrees(), tolerance);
            Assert.Equal(11, gmst.Hours);
            Assert.Equal(54, gmst.Minutes);
            Assert.Equal(7.5537420128439692, gmst.Seconds, tolerance);
            Assert.Equal(55.269441, lst.ToDecimalDegrees(), tolerance);
            Assert.Equal(3, lst.Hours);
            Assert.Equal(41, lst.Minutes);
            Assert.Equal(4.6644086795086537, lst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Local_Sidereal_Time_2024_Jul_4()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 7, 4, 18, 0, 0); // UTC
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);
            SexagesimalAngle L = new(-118, 14, 38); // longitude in Los Angeles, USA
            
            RightAscension gmst = new(st.GreenwichMean);
            RightAscension lst = st.ToLocalMean(L);

            Assert.Equal(12, gmst.Hours);
            Assert.Equal(52, gmst.Minutes);
            Assert.Equal(56.787442798599415, gmst.Seconds, tolerance);

            Assert.Equal(4, lst.Hours);
            Assert.Equal(59, lst.Minutes);
            Assert.Equal(58.254109465268016, lst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Local_Mean_Sidereal_Time_2024_Feb_25()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 2, 25, 18, 0, 0); // UTC
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);

            SexagesimalAngle L = new(-123, 15, 43.34);
            RightAscension lst = st.ToLocalMean(L);

            Assert.Equal(20, lst.Hours);
            Assert.Equal(7, lst.Minutes);
            Assert.Equal(21.70018610977877, lst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Local_Apparent_Sidereal_Time_2024_Feb_25()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 2, 25, 18, 0, 0); // UTC
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);

            SexagesimalAngle L = new(-123, 15, 43.34);
            RightAscension lst = st.ToLocalApparent(L);

            Assert.Equal(20, lst.Hours);
            Assert.Equal(7, lst.Minutes);
            Assert.Equal(21.45521161892276, lst.Seconds, tolerance);
        }

        [Fact]
        public void Test_Local_Hour_Angle_Moon_2024_Jul_4()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 7, 4, 17, 0, 0); // UTC
            Moment moment = new Moment(datetime);
            SiderealTime st = new(moment);

            SexagesimalAngle L = new(-118, 14, 38); // longitude in Los Angeles, USA
            RightAscension α = new(5.838); // Moon

            Degrees H = st.ToHourAngle(L, α);

            Assert.Equal(290.601449, H, tolerance);
        }

        [Fact]
        public void ToLocalMean_SumExceeds360Degrees_WrapsIntoValid24HourRange()
        {
            // J2000.0 (2000-01-01 12:00:00 UTC) -> GMST ≈ 280.46°
            var st = new SiderealTime(new Moment(2000, 1, 1, 12, 0, 0));
            var eastLongitude = new SexagesimalAngle(100, 0, 0); // 280.46 + 100 = 380.46°

            RightAscension lmst = st.ToLocalMean(eastLongitude);

            Assert.InRange(lmst.Hours, 0, 23);
            Assert.Equal(1, lmst.Hours); // 20.46° / 15 ≈ 1h 21m
        }

        [Fact]
        public void ToLocalApparent_SumExceeds360Degrees_WrapsIntoValid24HourRange()
        {
            var st = new SiderealTime(new Moment(2000, 1, 1, 12, 0, 0));
            var eastLongitude = new SexagesimalAngle(100, 0, 0);

            RightAscension last = st.ToLocalApparent(eastLongitude);

            Assert.InRange(last.Hours, 0, 23);
        }

        [Fact]
        public void ToHourAngle_BelowNegative360_WrapsInto0To360Range()
        {
            // Pick a moment where GMST is small (~10°): 2000-01-01 18:00:00 UTC -> GMST ≈ 10.71°
            var st = new SiderealTime(new Moment(2000, 1, 1, 18, 0, 0));
            var longitude = new SexagesimalAngle(120, 0, 0);
            var ra = new RightAscension(20, 0, 0); // 300°

            // 10.71 - 120 - 300 = -409.29° -> should wrap to ~310.71°
            Degrees hourAngle = st.ToHourAngle(longitude, ra);

            Assert.InRange((double)hourAngle, 0.0, 360.0);
        }

        [Fact]
        public void GreenwichApparent_IsWithinExpectedNutationRangeOfGreenwichMean()
        {
            var st = new SiderealTime(new Moment(1987, 4, 10, 0, 0, 0));
            double diff = Math.Abs((double)st.GreenwichApparent - (double)st.GreenwichMean);
            if (diff > 180.0) diff = 360.0 - diff;

            // Maximum equation of the equinoxes is ~17.2" * cos(23.4°) ≈ 0.0044°
            Assert.True(diff < 0.01, $"GAST-GMST difference was {diff}°, expected < 0.01°.");
        }
    }
}