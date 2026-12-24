using SquareWidget.Astronomy.Core.Converters;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class TopocentricConverterTests
    {
        [Fact]
        public void ToTopocentricPosition_AcceptsGregorianReformDates()
        {
            Moment moment = new(1582, 10, 10, 0, 0);
            EquatorialCoordinates position = new(new SexagesimalAngle(0), new RightAscension(0), new Degrees(0));

            EquatorialCoordinates result = TopocentricParallax.ToTopocentric(
                position, moment, new Degrees(0), new Degrees(0), 0, new Degrees(0.25));

            Assert.True(double.IsFinite(result.α.ToDecimalDegrees()));
        }

        [Fact]
        public void ToTopocentricPosition_RejectsJulianOnlyLeapDate()
        {
            Moment moment = new(1500, 2, 29, 0, 0);
            EquatorialCoordinates position = new(new SexagesimalAngle(0), new RightAscension(0), new Degrees(0));

            Assert.Throws<ArgumentOutOfRangeException>(() => TopocentricParallax.ToTopocentric(
                position, moment, new Degrees(0), new Degrees(0), 0, new Degrees(0.25)));
        }

        [Fact]
        public void ToTopocentricPosition_MatchesTopocentricParallax()
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates geocentric = new(
                new SexagesimalAngle(12.5),
                new RightAscension(120.0),
                new Degrees(23.4));

            EquatorialCoordinates direct = TopocentricParallax.ToTopocentric(
                geocentric,
                moment,
                new Degrees(45.0),
                new Degrees(-75.0),
                100.0,
                new Degrees(0.25));

            EquatorialCoordinates converted = TopocentricConverter.ToTopocentricPosition(
                geocentric,
                moment,
                new Degrees(45.0),
                new Degrees(-75.0),
                100.0,
                new Degrees(0.25));

            Assert.Equal(direct.α.ToDecimalDegrees(), converted.α.ToDecimalDegrees(), 10);
            Assert.Equal(direct.δ.ToDecimalDegrees(), converted.δ.ToDecimalDegrees(), 10);
            Assert.Equal(direct.ε.ToDegrees(), converted.ε.ToDegrees(), 10);
        }

        [Fact]
        public void ToTopocentricDistance_NormalizesEquivalentObserverLongitudes()
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension((double)new SiderealTime(moment).GreenwichMean),
                new Degrees(0.0));

            AstronomicalUnits atNegative180 =
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(1.0),
                    position,
                    moment,
                    new Degrees(0.0),
                    new Degrees(-180.0),
                    0.0);

            AstronomicalUnits atPositive180 =
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(1.0),
                    position,
                    moment,
                    new Degrees(0.0),
                    new Degrees(180.0),
                    0.0);

            Assert.Equal((double)atNegative180, (double)atPositive180, 12);
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(-1.0)]
        public void ToTopocentricDistance_RejectsInvalidGeocentricDistance(
            double distance)
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension(0.0),
                new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(distance),
                    position,
                    moment,
                    new Degrees(0.0),
                    new Degrees(0.0),
                    0.0));
        }

        [Theory]
        [InlineData(-90.01)]
        [InlineData(90.01)]
        [InlineData(double.NaN)]
        public void ToTopocentricDistance_RejectsInvalidObserverLatitude(
            double latitude)
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension(0.0),
                new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(1.0),
                    position,
                    moment,
                    new Degrees(latitude),
                    new Degrees(0.0),
                    0.0));
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void ToTopocentricDistance_RejectsInvalidObserverLongitude(
            double longitude)
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension(0.0),
                new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(1.0),
                    position,
                    moment,
                    new Degrees(0.0),
                    new Degrees(longitude),
                    0.0));
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(-6378137.0)]
        public void ToTopocentricDistance_RejectsInvalidElevation(
            double elevation)
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension(0.0),
                new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricDistance(
                    new AstronomicalUnits(1.0),
                    position,
                    moment,
                    new Degrees(0.0),
                    new Degrees(0.0),
                    elevation));
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void ToTopocentricAngularDiameter_RejectsInvalidDiameter(
            double diameter)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricAngularDiameter(
                    new Degrees(diameter),
                    new AstronomicalUnits(4.0),
                    new AstronomicalUnits(2.0)));
        }

        [Theory]
        [InlineData(0.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(-1.0)]
        public void ToTopocentricAngularDiameter_RejectsInvalidDistances(
            double distance)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricAngularDiameter(
                    new Degrees(2.0),
                    new AstronomicalUnits(distance),
                    new AstronomicalUnits(2.0)));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricAngularDiameter(
                    new Degrees(2.0),
                    new AstronomicalUnits(4.0),
                    new AstronomicalUnits(distance)));
        }

        [Fact]
        public void ToTopocentricAngularDiameter_PreservesZeroDiameter()
        {
            Degrees result = TopocentricConverter.ToTopocentricAngularDiameter(
                new Degrees(0.0),
                new AstronomicalUnits(4.0),
                new AstronomicalUnits(2.0));

            Assert.Equal(0.0, (double)result);
        }

        [Theory]
        [InlineData(90.01)]
        [InlineData(-90.01)]
        [InlineData(double.NaN)]
        public void ToTopocentricElongation_RejectsInvalidDeclination(
            double declination)
        {
            EquatorialCoordinates body = new(
                new SexagesimalAngle(declination),
                new RightAscension(0.0),
                new Degrees(0.0));
            EquatorialCoordinates sun = new(
                new SexagesimalAngle(0.0),
                new RightAscension(0.0),
                new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                TopocentricConverter.ToTopocentricElongation(body, sun));
        }

        [Theory]
        [InlineData(0.0, 180.0, 180.0)]
        [InlineData(359.0, 1.0, 2.0)]
        [InlineData(90.0, 90.0, 0.0)]
        public void ToTopocentricElongation_HandlesWrapAroundAndCoincidentPositions(
            double bodyRightAscension,
            double sunRightAscension,
            double expected)
        {
            EquatorialCoordinates body = new(
                new SexagesimalAngle(0.0),
                new RightAscension(bodyRightAscension),
                new Degrees(0.0));
            EquatorialCoordinates sun = new(
                new SexagesimalAngle(0.0),
                new RightAscension(sunRightAscension),
                new Degrees(0.0));

            Degrees elongation =
                TopocentricConverter.ToTopocentricElongation(body, sun);

            Assert.Equal(expected, (double)elongation, 10);
        }
    }
}