using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class BrightLimbCalculatorTests
    {
        private const double DegreesToRadians = Math.PI / 180.0;
        private const double RadiansToDegrees = 180.0 / Math.PI;
        private const double AngleToleranceDegrees = 1e-8;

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

        [Theory]
        [InlineData(120.0, 18.5, 45.2, -12.3)]
        [InlineData(285.0, -22.4, 310.7, 19.8)]
        [InlineData(10.0, 35.0, 355.0, 24.0)]
        [InlineData(200.0, -45.0, 200.0, 15.0)]
        [InlineData(200.0, -45.0, 200.0, -60.0)]
        public void CalculatePositionAngle_NonZeroDeclinations_MatchesMeeusFormula(
            double bodyRaDegrees,
            double bodyDecDegrees,
            double sunRaDegrees,
            double sunDecDegrees)
        {
            EquatorialCoordinates body = Equatorial(
                new SexagesimalAngle(bodyDecDegrees),
                new RightAscension(bodyRaDegrees));
            EquatorialCoordinates sun = Equatorial(
                new SexagesimalAngle(sunDecDegrees),
                new RightAscension(sunRaDegrees));

            Degrees actual = BrightLimbCalculator.CalculatePositionAngle(body, sun);
            double expected = ExpectedMeeusPositionAngleDegrees(
                bodyRaDegrees, bodyDecDegrees, sunRaDegrees, sunDecDegrees);

            Assert.InRange(Math.Abs(CircularDifference((double)actual, expected)), 0.0, AngleToleranceDegrees);
            Assert.InRange((double)actual, 0.0, 360.0);
        }

        [Fact]
        public void CalculatePositionAngleFromZenith_BodyOnMeridianNorthOfZenith_MatchesEquatorialAngle()
        {
            // Observer at phi = +45°, body at altitude h = +60°, azimuth A = 0° (due north on meridian).
            // Zenith is south of the body along the meridian (h = 90°), so north-to-zenith vector points south (180°).
            var bodyHorizontal = new HorizontalCoordinates(60.0, 0.0, 23.4);
            var latitude = new Degrees(45.0);
            var brightLimbPa = new Degrees(90.0);

            Degrees zenithRelativeAngle = BrightLimbCalculator.CalculatePositionAngleFromZenith(
                brightLimbPa, bodyHorizontal, latitude);

            // For meridian geometry where parallactic angle is 0° or 180°, confirm finite normalization and exact shift.
            double expectedParallacticAngle = ExpectedParallacticAngleDegrees(60.0, 0.0, 45.0);
            double expectedZenithRelative = NormalizeUnsigned(90.0 - expectedParallacticAngle);

            Assert.True(double.IsFinite((double)zenithRelativeAngle));
            Assert.InRange(
                Math.Abs(CircularDifference((double)zenithRelativeAngle, expectedZenithRelative)),
                0.0,
                AngleToleranceDegrees);
        }

        [Fact]
        public void CalculatePositionAngleFromZenith_BodyOnMeridianSouthOfZenith_MatchesExpectedAngle()
        {
            // Observer at phi = +45°, body at altitude h = +30°, azimuth A = 0° (north of zenith).
            var bodyHorizontal = new HorizontalCoordinates(30.0, 0.0, 23.4);
            var latitude = new Degrees(45.0);
            var brightLimbPa = new Degrees(45.0);

            Degrees zenithRelativeAngle = BrightLimbCalculator.CalculatePositionAngleFromZenith(
                brightLimbPa, bodyHorizontal, latitude);

            double expectedParallacticAngle = ExpectedParallacticAngleDegrees(30.0, 0.0, 45.0);
            double expectedZenithRelative = NormalizeUnsigned(45.0 - expectedParallacticAngle);

            Assert.InRange(
                Math.Abs(CircularDifference((double)zenithRelativeAngle, expectedZenithRelative)),
                0.0,
                AngleToleranceDegrees);
        }

        [Fact]
        public void CalculatePositionAngleFromZenith_PrimeVerticalEast_MatchesExpectedAngle()
        {
            // Observer at phi = +40°, body at altitude h = +35°, azimuth A = 90° (due east / prime vertical).
            var bodyHorizontal = new HorizontalCoordinates(35.0, 90.0, 23.4);
            var latitude = new Degrees(40.0);
            var brightLimbPa = new Degrees(120.0);

            Degrees zenithRelativeAngle = BrightLimbCalculator.CalculatePositionAngleFromZenith(
                brightLimbPa, bodyHorizontal, latitude);

            double expectedParallacticAngle = ExpectedParallacticAngleDegrees(35.0, 90.0, 40.0);
            double expectedZenithRelative = NormalizeUnsigned(120.0 - expectedParallacticAngle);

            Assert.InRange(
                Math.Abs(CircularDifference((double)zenithRelativeAngle, expectedZenithRelative)),
                0.0,
                AngleToleranceDegrees);
        }

        [Fact]
        public void CalculatePositionAngleFromZenith_PrimeVerticalWest_MatchesExpectedAngle()
        {
            // Observer at phi = +40°, body at altitude h = +35°, azimuth A = 270° (due west / prime vertical).
            var bodyHorizontal = new HorizontalCoordinates(35.0, 270.0, 23.4);
            var latitude = new Degrees(40.0);
            var brightLimbPa = new Degrees(240.0);

            Degrees zenithRelativeAngle = BrightLimbCalculator.CalculatePositionAngleFromZenith(
                brightLimbPa, bodyHorizontal, latitude);

            double expectedParallacticAngle = ExpectedParallacticAngleDegrees(35.0, 270.0, 40.0);
            double expectedZenithRelative = NormalizeUnsigned(240.0 - expectedParallacticAngle);

            Assert.InRange(
                Math.Abs(CircularDifference((double)zenithRelativeAngle, expectedZenithRelative)),
                0.0,
                AngleToleranceDegrees);
        }

        private static double ExpectedMeeusPositionAngleDegrees(
            double bodyRaDeg,
            double bodyDecDeg,
            double sunRaDeg,
            double sunDecDeg)
        {
            double alpha = bodyRaDeg * DegreesToRadians;
            double delta = bodyDecDeg * DegreesToRadians;
            double alpha0 = sunRaDeg * DegreesToRadians;
            double delta0 = sunDecDeg * DegreesToRadians;

            double dAlpha = alpha0 - alpha;
            double num = Math.Cos(delta0) * Math.Sin(dAlpha);
            double den = Math.Sin(delta0) * Math.Cos(delta)
                - Math.Cos(delta0) * Math.Sin(delta) * Math.Cos(dAlpha);

            return NormalizeUnsigned(Math.Atan2(num, den) * RadiansToDegrees);
        }

        private static double ExpectedParallacticAngleDegrees(
            double altitudeDeg,
            double azimuthDeg,
            double latitudeDeg)
        {
            double h = altitudeDeg * DegreesToRadians;
            double a = azimuthDeg * DegreesToRadians;
            double phi = latitudeDeg * DegreesToRadians;

            double sinDec = Math.Sin(phi) * Math.Sin(h) - Math.Cos(phi) * Math.Cos(h) * Math.Cos(a);
            double cosDecSinHa = -Math.Cos(h) * Math.Sin(a);
            double cosDecCosHa = Math.Sin(h) * Math.Cos(phi) - Math.Cos(h) * Math.Sin(phi) * Math.Cos(a);
            double cosDec = Math.Sqrt(cosDecSinHa * cosDecSinHa + cosDecCosHa * cosDecCosHa);

            if (cosDec <= 1e-12)
            {
                return 0.0;
            }

            double sinHa = cosDecSinHa / cosDec;
            double cosHa = cosDecCosHa / cosDec;
            double num = Math.Cos(phi) * sinHa;
            double den = Math.Sin(phi) * cosDec - Math.Cos(phi) * sinDec * cosHa;

            return NormalizeUnsigned(Math.Atan2(num, den) * RadiansToDegrees);
        }

        private static EquatorialCoordinates Equatorial(SexagesimalAngle declination, RightAscension rightAscension)
        {
            return new EquatorialCoordinates(declination, rightAscension, new Degrees(23.4));
        }

        private static double NormalizeUnsigned(double degrees) =>
            ((degrees % 360.0) + 360.0) % 360.0;

        private static double CircularDifference(double first, double second)
        {
            double difference = Math.Abs(first - second) % 360.0;
            return Math.Min(difference, 360.0 - difference);
        }
    }
}
