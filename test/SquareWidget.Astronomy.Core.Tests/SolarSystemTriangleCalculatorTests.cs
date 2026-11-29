using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class SolarSystemTriangleCalculatorTests
    {
        private const double AngleToleranceDegrees = 1e-6;
        private const double NearCollinearAngleToleranceDegrees = 1e-3;

        [Fact]
        public void CalculateInteriorAngles_ReturnsNamedAnglesThatSumTo180Degrees()
        {
            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(1.0),
                new AstronomicalUnits(Math.Sqrt(2.0)),
                new AstronomicalUnits(1.0));

            Assert.Equal(90.0, (double)angles.SunVertexAngle, 10);
            Assert.Equal(45.0, (double)angles.EarthVertexAngle, 10);
            Assert.Equal(45.0, (double)angles.BodyVertexAngle, 10);
            Assert.Equal(180.0,
                (double)angles.SunVertexAngle + angles.EarthVertexAngle + angles.BodyVertexAngle,
                10);
        }

        [Fact]
        public void CalculateNamedAngles_ReturnsTheAngleAtTheDocumentedVertex()
        {
            AstronomicalUnits sunToBody = new(1.0);
            AstronomicalUnits earthToBody = new(1.0);
            AstronomicalUnits sunToEarth = new(1.0);

            Assert.Equal(60.0, (double)SolarSystemTriangleCalculator.CalculateAngleAtSun(
                sunToBody, earthToBody, sunToEarth), 10);
            Assert.Equal(60.0, (double)SolarSystemTriangleCalculator.CalculateGeocentricElongationAtEarth(
                sunToBody, earthToBody, sunToEarth), 10);
            Assert.Equal(60.0, (double)SolarSystemTriangleCalculator.CalculatePhaseAngleAtBody(
                sunToBody, earthToBody, sunToEarth), 10);
        }

        [Fact]
        public void CalculateMaximumElongationForInnerBody_UsesOrbitRadiusToEarthDistanceRatio()
        {
            Degrees maximumElongation = SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                new AstronomicalUnits(0.5),
                new AstronomicalUnits(1.0));

            Assert.Equal(30.0, (double)maximumElongation, 10);
        }

        [Fact]
        public void CalculateMaximumPhaseAngleForOuterBody_UsesEarthDistanceToOrbitRadiusRatio()
        {
            Degrees maximumPhaseAngle = SolarSystemTriangleCalculator.CalculateMaximumPhaseAngleForOuterBody(
                new AstronomicalUnits(2.0),
                new AstronomicalUnits(1.0));

            Assert.Equal(30.0, (double)maximumPhaseAngle, 10);
        }

        [Fact]
        public void InnerAndOuterBounds_AreRightAnglesWhenRadiiAreEqual()
        {
            AstronomicalUnits equalRadius = new(1.0);

            Assert.Equal(90.0, (double)SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                equalRadius, equalRadius), 10);
            Assert.Equal(90.0, (double)SolarSystemTriangleCalculator.CalculateMaximumPhaseAngleForOuterBody(
                equalRadius, equalRadius), 10);
        }

        [Theory]
        [InlineData(0.0, 1.0)]
        [InlineData(double.NaN, 1.0)]
        [InlineData(1.0, double.PositiveInfinity)]
        public void CalculateInteriorAngles_RejectsNonPositiveOrNonFiniteSides(
            double sunToBody,
            double earthToBody)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.CalculateInteriorAngles(
                    new AstronomicalUnits(sunToBody),
                    new AstronomicalUnits(earthToBody),
                    new AstronomicalUnits(1.0)));
        }

        [Fact]
        public void CalculateInteriorAngles_RejectsSidesThatCannotFormATriangle()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.CalculateInteriorAngles(
                    new AstronomicalUnits(1.0),
                    new AstronomicalUnits(2.1),
                    new AstronomicalUnits(1.0)));
        }

        [Theory]
        [InlineData(1.1, 1.0)]
        [InlineData(0.9, 1.0)]
        public void InnerAndOuterBounds_RejectTheWrongRelativeRadii(
            double bodyRadius,
            double earthRadius)
        {
            if (bodyRadius > earthRadius)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                        new AstronomicalUnits(bodyRadius),
                        new AstronomicalUnits(earthRadius)));
            }
            else
            {
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    SolarSystemTriangleCalculator.CalculateMaximumPhaseAngleForOuterBody(
                        new AstronomicalUnits(bodyRadius),
                        new AstronomicalUnits(earthRadius)));
            }
        }

        [Fact]
        public void CalculateInteriorAngles_HandlesCollinearOppositionWithoutNaN()
        {
            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(1.0),
                new AstronomicalUnits(2.0),
                new AstronomicalUnits(1.0));

            Assert.Equal(180.0, (double)angles.SunVertexAngle, 10);
            Assert.Equal(0.0, (double)angles.EarthVertexAngle, 10);
            Assert.Equal(0.0, (double)angles.BodyVertexAngle, 10);
        }

        [Fact]
        public void CalculateInteriorAngles_ClampsNearCollinearRoundingDrift()
        {
            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(1.0),
                new AstronomicalUnits(1.999999999999),
                new AstronomicalUnits(1.0));

            Assert.All(
                new[] { angles.SunVertexAngle, angles.EarthVertexAngle, angles.BodyVertexAngle },
                angle => Assert.True(double.IsFinite(angle)));
            Assert.Equal(180.0,
                (double)angles.SunVertexAngle + angles.EarthVertexAngle + angles.BodyVertexAngle,
                8);
        }

        [Theory]
        [InlineData(90.0, true, false, false)]
        [InlineData(180.0, false, true, false)]
        [InlineData(0.0, false, false, true)]
        [InlineData(91.0, true, false, false)]
        public void ConfigurationPredicates_CompareGeocentricElongationWithTolerance(
            double elongation,
            bool nearQuadrature,
            bool nearOpposition,
            bool nearConjunction)
        {
            Degrees angle = new(elongation);
            Degrees tolerance = new(1.0);

            Assert.Equal(nearQuadrature, SolarSystemTriangleCalculator.IsNearQuadrature(angle, tolerance));
            Assert.Equal(nearOpposition, SolarSystemTriangleCalculator.IsNearOpposition(angle, tolerance));
            Assert.Equal(nearConjunction, SolarSystemTriangleCalculator.IsNearConjunction(angle, tolerance));
        }

        [Fact]
        public void ConfigurationOffsets_ReturnAngularDistanceFromEachConfiguration()
        {
            Degrees elongation = new(75.0);

            Assert.Equal(15.0, (double)SolarSystemTriangleCalculator.CalculateQuadratureOffset(elongation));
            Assert.Equal(105.0, (double)SolarSystemTriangleCalculator.CalculateOppositionOffset(elongation));
            Assert.Equal(75.0, (double)SolarSystemTriangleCalculator.CalculateConjunctionOffset(elongation));
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(180.1)]
        [InlineData(double.NaN)]
        public void ConfigurationPredicates_RejectInvalidGeocentricElongation(double elongation)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.IsNearConjunction(new Degrees(elongation), new Degrees(1.0)));
        }

        [Theory]
        [InlineData(-0.1)]
        [InlineData(double.NaN)]
        [InlineData(180.1)]
        public void ConfigurationPredicates_RejectInvalidTolerance(double tolerance)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.IsNearConjunction(new Degrees(0.0), new Degrees(tolerance)));
        }

        [Fact]
        public void CalculateInteriorAngles_RightTriangleAtBody_ReturnsExpectedAnglesAndSum180()
        {
            // Sun-to-body = 0.723 AU, Earth-to-body = 0.800 AU, Sun-to-Earth = sqrt(0.723^2 + 0.800^2)
            double sunToBody = 0.723;
            double earthToBody = 0.800;
            double sunToEarth = Math.Sqrt(sunToBody * sunToBody + earthToBody * earthToBody);

            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(sunToBody),
                new AstronomicalUnits(earthToBody),
                new AstronomicalUnits(sunToEarth));

            double expectedSunAngle = Math.Atan2(earthToBody, sunToBody) * (180.0 / Math.PI);
            double expectedEarthAngle = Math.Atan2(sunToBody, earthToBody) * (180.0 / Math.PI);
            double expectedBodyAngle = 90.0;

            Assert.InRange(Math.Abs((double)angles.SunVertexAngle - expectedSunAngle), 0.0, AngleToleranceDegrees);
            Assert.InRange(Math.Abs((double)angles.EarthVertexAngle - expectedEarthAngle), 0.0, AngleToleranceDegrees);
            Assert.InRange(Math.Abs((double)angles.BodyVertexAngle - expectedBodyAngle), 0.0, AngleToleranceDegrees);

            double sum = (double)angles.SunVertexAngle
                + (double)angles.EarthVertexAngle
                + (double)angles.BodyVertexAngle;
            Assert.InRange(Math.Abs(sum - 180.0), 0.0, AngleToleranceDegrees);
        }

        [Fact]
        public void IndividualAngleMethods_MatchInteriorAnglesProperties()
        {
            var sunToBody = new AstronomicalUnits(1.524);
            var earthToBody = new AstronomicalUnits(0.950);
            var sunToEarth = new AstronomicalUnits(1.000);

            SolarSystemTriangleAngles interior = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                sunToBody, earthToBody, sunToEarth);

            Degrees sunAngle = SolarSystemTriangleCalculator.CalculateAngleAtSun(
                sunToBody, earthToBody, sunToEarth);
            Degrees elongation = SolarSystemTriangleCalculator.CalculateGeocentricElongationAtEarth(
                sunToBody, earthToBody, sunToEarth);
            Degrees phaseAngle = SolarSystemTriangleCalculator.CalculatePhaseAngleAtBody(
                sunToBody, earthToBody, sunToEarth);

            Assert.Equal((double)interior.SunVertexAngle, (double)sunAngle, precision: 12);
            Assert.Equal((double)interior.EarthVertexAngle, (double)elongation, precision: 12);
            Assert.Equal((double)interior.BodyVertexAngle, (double)phaseAngle, precision: 12);

            double angleSum = (double)sunAngle + (double)elongation + (double)phaseAngle;
            Assert.InRange(Math.Abs(angleSum - 180.0), 0.0, AngleToleranceDegrees);
        }

        [Fact]
        public void CalculateMaximumElongationForInnerBody_ValidRadii_ReturnsAsinRatioInDegrees()
        {
            double bodyRadius = 0.723332; // ~Venus semi-major axis in AU
            double earthRadius = 1.0;

            Degrees maxElongation = SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                new AstronomicalUnits(bodyRadius),
                new AstronomicalUnits(earthRadius));

            double expectedDegrees = Math.Asin(bodyRadius / earthRadius) * (180.0 / Math.PI);
            Assert.InRange(Math.Abs((double)maxElongation - expectedDegrees), 0.0, AngleToleranceDegrees);
        }

        [Fact]
        public void CalculateMaximumElongationForInnerBody_EqualRadii_Returns90DegreesWithoutNaN()
        {
            Degrees maxElongation = SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                new AstronomicalUnits(1.0),
                new AstronomicalUnits(1.0));

            Assert.True(double.IsFinite((double)maxElongation));
            Assert.InRange(Math.Abs((double)maxElongation - 90.0), 0.0, AngleToleranceDegrees);
        }

        [Fact]
        public void CalculateMaximumElongationForInnerBody_BodyRadiusExceedsEarth_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.CalculateMaximumElongationForInnerBody(
                    new AstronomicalUnits(1.524),
                    new AstronomicalUnits(1.0)));
        }

        [Fact]
        public void CalculateMaximumPhaseAngleForOuterBody_ValidRadii_ReturnsAsinRatioInDegrees()
        {
            double bodyRadius = 1.523679; // ~Mars semi-major axis in AU
            double earthRadius = 1.0;

            Degrees maxPhaseAngle = SolarSystemTriangleCalculator.CalculateMaximumPhaseAngleForOuterBody(
                new AstronomicalUnits(bodyRadius),
                new AstronomicalUnits(earthRadius));

            double expectedDegrees = Math.Asin(earthRadius / bodyRadius) * (180.0 / Math.PI);
            Assert.InRange(Math.Abs((double)maxPhaseAngle - expectedDegrees), 0.0, AngleToleranceDegrees);
        }

        [Fact]
        public void CalculateMaximumPhaseAngleForOuterBody_BodyRadiusLessThanEarth_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.CalculateMaximumPhaseAngleForOuterBody(
                    new AstronomicalUnits(0.387),
                    new AstronomicalUnits(1.0)));
        }

        [Fact]
        public void ConfigurationOffsets_AndProximityPredicates_BehaveAsExpected()
        {
            var elongation = new Degrees(92.5);
            var tolerance = new Degrees(3.0);

            Degrees quadOffset = SolarSystemTriangleCalculator.CalculateQuadratureOffset(elongation);
            Degrees oppOffset = SolarSystemTriangleCalculator.CalculateOppositionOffset(elongation);
            Degrees conjOffset = SolarSystemTriangleCalculator.CalculateConjunctionOffset(elongation);

            Assert.InRange(Math.Abs((double)quadOffset - 2.5), 0.0, 1e-12);
            Assert.InRange(Math.Abs((double)oppOffset - 87.5), 0.0, 1e-12);
            Assert.InRange(Math.Abs((double)conjOffset - 92.5), 0.0, 1e-12);

            Assert.True(SolarSystemTriangleCalculator.IsNearQuadrature(elongation, tolerance));
            Assert.False(SolarSystemTriangleCalculator.IsNearOpposition(elongation, tolerance));
            Assert.False(SolarSystemTriangleCalculator.IsNearConjunction(elongation, tolerance));
        }

        [Fact]
        public void NearCollinearConjunction_SmallPerturbation_DoesNotProduceNaNAndSumsTo180()
        {
            // Near superior conjunction: Sun (S), Earth (E), Body (B) nearly aligned with Sun between Earth and Body
            double sunToEarth = 1.0;
            double sunToBody = 1.5;
            double perturbation = 1e-11;
            double earthToBody = sunToEarth + sunToBody - perturbation;

            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(sunToBody),
                new AstronomicalUnits(earthToBody),
                new AstronomicalUnits(sunToEarth));

            Assert.True(double.IsFinite((double)angles.SunVertexAngle));
            Assert.True(double.IsFinite((double)angles.EarthVertexAngle));
            Assert.True(double.IsFinite((double)angles.BodyVertexAngle));

            Assert.InRange(Math.Abs((double)angles.EarthVertexAngle - 0.0), 0.0, NearCollinearAngleToleranceDegrees);
            Assert.InRange(Math.Abs((double)angles.BodyVertexAngle - 0.0), 0.0, NearCollinearAngleToleranceDegrees);

            double sum = (double)angles.SunVertexAngle
                + (double)angles.EarthVertexAngle
                + (double)angles.BodyVertexAngle;
            Assert.InRange(Math.Abs(sum - 180.0), 0.0, NearCollinearAngleToleranceDegrees);
        }

        [Fact]
        public void NearCollinearOpposition_SmallPerturbation_DoesNotProduceNaNAndSumsTo180()
        {
            // Near opposition: Earth (E) between Sun (S) and outer body (B)
            double sunToEarth = 1.0;
            double earthToBody = 1.2;
            double perturbation = 1e-11;
            double sunToBody = sunToEarth + earthToBody - perturbation;

            SolarSystemTriangleAngles angles = SolarSystemTriangleCalculator.CalculateInteriorAngles(
                new AstronomicalUnits(sunToBody),
                new AstronomicalUnits(earthToBody),
                new AstronomicalUnits(sunToEarth));

            Assert.True(double.IsFinite((double)angles.SunVertexAngle));
            Assert.True(double.IsFinite((double)angles.EarthVertexAngle));
            Assert.True(double.IsFinite((double)angles.BodyVertexAngle));

            Assert.InRange(Math.Abs((double)angles.EarthVertexAngle - 180.0), 0.0, NearCollinearAngleToleranceDegrees);

            double sum = (double)angles.SunVertexAngle
                + (double)angles.EarthVertexAngle
                + (double)angles.BodyVertexAngle;
            Assert.InRange(Math.Abs(sum - 180.0), 0.0, NearCollinearAngleToleranceDegrees);
        }

        [Fact]
        public void ValidateTriangle_ImpossibleSideLengths_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SolarSystemTriangleCalculator.CalculateInteriorAngles(
                    new AstronomicalUnits(0.5),
                    new AstronomicalUnits(0.5),
                    new AstronomicalUnits(5.0)));
        }
    }
}
