using SquareWidget.Astronomy.Core.Converters;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class PrecessionConverterTests
    {
        private const double Tolerance = 0.0001;

        [Theory]
        [InlineData(1950, 6, 15)]
        [InlineData(2000, 1, 1)]
        [InlineData(2026, 6, 15)]
        [InlineData(2050, 12, 31)]
        public void EquatorialRoundTrip_PreservesCoordinatesAcrossEras(
            int year,
            int month,
            int day)
        {
            Moment moment = new(year, month, day, 12, 0);
            EquatorialCoordinates original = CreatePolluxCoordinates();

            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EquatorialCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            Assert.Equal(original.α.ToDecimalDegrees(),
                roundTrip.α.ToDecimalDegrees(), Tolerance);
            Assert.Equal(original.δ.ToDecimalDegrees(),
                roundTrip.δ.ToDecimalDegrees(), Tolerance);
        }

        [Theory]
        [InlineData(1950, 6, 15)]
        [InlineData(2026, 6, 15)]
        [InlineData(2050, 12, 31)]
        public void EclipticalRoundTrip_PreservesCoordinatesAcrossEras(
            int year,
            int month,
            int day)
        {
            Moment moment = new(year, month, day, 12, 0);
            EclipticalCoordinates original = new(
                new Degrees(113.215630),
                new Degrees(6.684170),
                new Degrees(23.4392911));

            EclipticalCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EclipticalCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            AssertDegreesNear(original.λ.ToDegrees(),
                roundTrip.λ.ToDegrees(), Tolerance);
            Assert.Equal(original.β.ToDegrees(),
                roundTrip.β.ToDegrees(), Tolerance);
        }

        [Fact]
        public void ToDateOfDate_AtJ2000_AppliesNutation()
        {
            Moment j2000 = Moment.GetJ2000Moment();
            EquatorialCoordinates original = CreatePolluxCoordinates();

            EquatorialCoordinates result =
                PrecessionConverter.ToDateOfDate(original, j2000);

            Assert.Equal(116.32427972002262,
                result.α.ToDecimalDegrees(), Tolerance);
            Assert.Equal(28.025429966613824,
                result.δ.ToDecimalDegrees(), Tolerance);
        }

        [Theory]
        [InlineData(0.001)]
        [InlineData(359.999)]
        [InlineData(360.0)]
        [InlineData(720.0)]
        public void EquatorialRoundTrip_NormalizesRightAscensionWrapAround(
            double rightAscensionDegrees)
        {
            Moment moment = new(2026, 6, 15, 12, 0);
            EquatorialCoordinates original = new(
                new SexagesimalAngle(0, 0, 0),
                new RightAscension(rightAscensionDegrees),
                new Degrees(23.4392911));

            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EquatorialCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            Assert.InRange(roundTrip.α.ToDecimalDegrees(), 0, 360);
            AssertDegreesNear(new Degrees(rightAscensionDegrees).ToReducedAngle(),
                new Degrees(roundTrip.α.ToDecimalDegrees()).ToReducedAngle(),
                Tolerance);
        }

        [Theory]
        [InlineData(89.999)]
        [InlineData(-89.999)]
        [InlineData(90.0)]
        [InlineData(-90.0)]
        [InlineData(0.0)]
        public void EquatorialRoundTrip_PreservesDeclinationEdgeValues(
            double declinationDegrees)
        {
            Moment moment = new(2050, 1, 1, 12, 0);
            EquatorialCoordinates original = new(
                new SexagesimalAngle(declinationDegrees),
                new RightAscension(180.0),
                new Degrees(23.4392911));

            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EquatorialCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            Assert.Equal(declinationDegrees,
                roundTrip.δ.ToDecimalDegrees(), Tolerance);

            Assert.IsType<RightAscension>(roundTrip.α);
            Assert.IsType<SexagesimalAngle>(roundTrip.δ);
            Assert.IsType<Radians>(roundTrip.ε);
        }

        [Theory]
        [InlineData(0.001)]
        [InlineData(359.999)]
        [InlineData(360.0)]
        public void EclipticalRoundTrip_NormalizesLongitudeWrapAround(
            double longitudeDegrees)
        {
            Moment moment = new(2000, 1, 1, 12, 0);
            EclipticalCoordinates original = new(
                new Degrees(longitudeDegrees),
                new Degrees(0),
                new Degrees(23.4392911));

            EclipticalCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EclipticalCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            AssertDegreesNear(longitudeDegrees,
                roundTrip.λ.ToDegrees(), Tolerance);
        }

        [Fact]
        public void ToDateOfDate_ReturnsTargetDateObliquity()
        {
            Moment moment = new(2026, 6, 15, 12, 0);
            EquatorialCoordinates original = CreatePolluxCoordinates();

            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);

            Assert.Equal(new Earth(moment).MeanObliquity.ToDegrees(),
                dateOfDate.ε.ToDegrees(), Tolerance);
        }

        [Fact]
        public void ToJ2000_ReturnsJ2000Obliquity()
        {
            Moment moment = new(2026, 6, 15, 12, 0);
            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(CreatePolluxCoordinates(), moment);

            EquatorialCoordinates j2000 =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            Assert.Equal(23.4392911,
                j2000.ε.ToDegrees(), Tolerance);
        }

        [Fact]
        public void Moment_NaNJulianDay_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => new Moment(double.NaN));
        }

        [Theory]
        [InlineData(-1, 0, 0)]
        [InlineData(24, 0, 0)]
        [InlineData(12, 60, 0)]
        [InlineData(12, 0, 60)]
        public void RightAscension_InvalidHmsValues_AreRejected(
            int hours,
            int minutes,
            double seconds)
        {
            Assert.Throws<ArgumentException>(
                () => new RightAscension(hours, minutes, seconds));
        }

        [Fact]
        public void CoordinateTypes_ArePreservedByRoundTrip()
        {
            Moment moment = new(2026, 6, 15, 12, 0);
            EquatorialCoordinates original = CreatePolluxCoordinates();

            EquatorialCoordinates dateOfDate =
                PrecessionConverter.ToDateOfDate(original, moment);
            EquatorialCoordinates roundTrip =
                PrecessionConverter.ToJ2000(dateOfDate, moment);

            Assert.IsType<RightAscension>(roundTrip.α);
            Assert.IsType<SexagesimalAngle>(roundTrip.δ);
            Assert.IsType<Radians>(roundTrip.ε);
        }

        private static EquatorialCoordinates CreatePolluxCoordinates()
        {
            return new(
                new SexagesimalAngle(28, 1, 34.26),
                new RightAscension(7, 45, 18.946),
                new Degrees(23.4392911));
        }

        private static void AssertDegreesNear(
            double expected,
            double actual,
            double tolerance)
        {
            double difference = (actual - expected) % 360.0;
            if (difference > 180.0)
            {
                difference -= 360.0;
            }
            else if (difference < -180.0)
            {
                difference += 360.0;
            }

            Assert.InRange(Math.Abs(difference), 0.0, tolerance);
        }
    }
}