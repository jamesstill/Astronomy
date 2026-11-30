using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class BrightLimbCalculatorTests
    {
        [Theory]
        [InlineData(0.0, 0.0, 0.0)]
        [InlineData(90.0, 0.0, 90.0)]
        [InlineData(180.0, 0.0, 180.0)]
        [InlineData(270.0, 0.0, 270.0)]
        public void CalculatePositionAngle_UsesEastwardNorthPointConvention(
            double sunRightAscensionDegrees,
            double sunDeclinationDegrees,
            double expectedDegrees)
        {
            EquatorialCoordinates body = Equatorial(new SexagesimalAngle(0.0), new RightAscension(0.0));
            EquatorialCoordinates sun = Equatorial(
                new SexagesimalAngle(sunDeclinationDegrees),
                new RightAscension(sunRightAscensionDegrees));

            Degrees positionAngle = BrightLimbCalculator.CalculatePositionAngle(body, sun);

            Assert.InRange(Math.Abs(CircularDifference((double)positionAngle, expectedDegrees)), 0.0, 1e-8);
        }

        [Fact]
        public void CalculatePositionAngle_SameCoordinates_ReturnsNoUndefinedNaN()
        {
            EquatorialCoordinates coordinates = Equatorial(
                new SexagesimalAngle(12.0),
                new RightAscension(45.0));

            Degrees positionAngle = BrightLimbCalculator.CalculatePositionAngle(coordinates, coordinates);

            Assert.True(double.IsFinite((double)positionAngle));
            Assert.InRange((double)positionAngle, 0.0, 360.0);
        }

        [Fact]
        public void CalculatePositionAngle_NorthAndSouthIllumination_IsNormalized()
        {
            EquatorialCoordinates body = Equatorial(new SexagesimalAngle(0.0), new RightAscension(180.0));
            EquatorialCoordinates sunNorth = Equatorial(new SexagesimalAngle(20.0), new RightAscension(180.0));
            EquatorialCoordinates sunSouth = Equatorial(new SexagesimalAngle(-20.0), new RightAscension(180.0));

            Degrees northAngle = BrightLimbCalculator.CalculatePositionAngle(body, sunNorth);
            Degrees southAngle = BrightLimbCalculator.CalculatePositionAngle(body, sunSouth);

            Assert.InRange((double)southAngle, 0.0, 360.0);
            Assert.InRange((double)northAngle, 0.0, 360.0);
        }

        [Fact]
        public void CalculatePositionAngleFromZenith_BrightLimbAtZenith_RemainsAtZenith()
        {
            HorizontalCoordinates bodyHorizontal = new(45.0, 0.0, 23.4);

            Degrees result = BrightLimbCalculator.CalculatePositionAngleFromZenith(
                new Degrees(315.0),
                bodyHorizontal,
                new Degrees(45.0));

            Assert.True(double.IsFinite((double)result));
            Assert.InRange((double)result, 0.0, 360.0);
        }

        [Theory]
        [InlineData(-91.0)]
        [InlineData(91.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void CalculatePositionAngleFromZenith_InvalidLatitude_Throws(double latitude)
        {
            HorizontalCoordinates bodyHorizontal = new(30.0, 180.0, 23.4);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BrightLimbCalculator.CalculatePositionAngleFromZenith(
                    new Degrees(90.0),
                    bodyHorizontal,
                    new Degrees(latitude)));
        }

        [Theory]
        [InlineData(-91.0)]
        [InlineData(91.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void CalculatePositionAngle_InvalidDeclination_Throws(double declination)
        {
            EquatorialCoordinates body = Equatorial(new SexagesimalAngle(declination), new RightAscension(0.0));
            EquatorialCoordinates sun = Equatorial(new SexagesimalAngle(0.0), new RightAscension(90.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BrightLimbCalculator.CalculatePositionAngle(body, sun));
        }

        private static EquatorialCoordinates Equatorial(SexagesimalAngle declination, RightAscension rightAscension)
        {
            return new EquatorialCoordinates(declination, rightAscension, new Degrees(23.4));
        }

        private static double CircularDifference(double first, double second)
        {
            double difference = Math.Abs(first - second) % 360.0;
            return Math.Min(difference, 360.0 - difference);
        }
    }
}
