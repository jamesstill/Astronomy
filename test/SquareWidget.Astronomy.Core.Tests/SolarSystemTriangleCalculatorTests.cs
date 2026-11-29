using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class SolarSystemTriangleCalculatorTests
    {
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
    }
}
