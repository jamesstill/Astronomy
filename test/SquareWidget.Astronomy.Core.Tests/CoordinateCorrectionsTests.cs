using SquareWidget.Astronomy.Core.Converters;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class CoordinateCorrectionsTests
    {
        [Fact]
        public void AtmosphericRefraction_IncreasesAltitudeMoreNearHorizon()
        {
            double horizonCorrection = AtmosphericRefraction.CalculateCorrectionDegrees(0.0);
            double highAltitudeCorrection = AtmosphericRefraction.CalculateCorrectionDegrees(45.0);

            Assert.True(horizonCorrection > highAltitudeCorrection);
            Assert.InRange(horizonCorrection, 0.4, 0.6);
            Assert.InRange(highAltitudeCorrection, 0.0, 0.03);
        }

        [Fact]
        public void AtmosphericRefraction_PreservesAzimuthAndEpsilon_AndIsMonotonic()
        {
            HorizontalCoordinates input = new(0.0, 137.5, 23.4);
            HorizontalCoordinates corrected = AtmosphericRefraction.Correct(input);
            double previousAltitude = -1.0;

            Assert.True(corrected.h > input.h);
            Assert.Equal((double)input.A, (double)corrected.A);
            Assert.Equal((double)input.ε, (double)corrected.ε);

            for (double altitude = -1.0; altitude <= 90.0; altitude += 1.0)
            {
                double apparentAltitude = altitude + AtmosphericRefraction.CalculateCorrectionDegrees(altitude);
                Assert.True(apparentAltitude >= previousAltitude);
                Assert.True(apparentAltitude <= 90.0);
                previousAltitude = apparentAltitude;
            }
        }

        [Fact]
        public void AtmosphericRefraction_HandlesHorizonAndZenithBoundaries()
        {
            Assert.True(AtmosphericRefraction.CalculateCorrectionDegrees(-1.0) > 0.0);
            Assert.True(AtmosphericRefraction.CalculateCorrectionDegrees(0.0) > 0.0);
            Assert.Equal(0.0, AtmosphericRefraction.CalculateCorrectionDegrees(90.0));
            Assert.Equal(90.0, AtmosphericRefraction.Correct(new HorizontalCoordinates(90.0, 0.0, 0.0)).h);
        }

        [Fact]
        public void AtmosphericRefraction_CorrectedCoordinatesRoundTripThroughEquatorialCoordinates()
        {
            Moment moment = new(2024, 3, 20, 12, 0);
            SexagesimalAngle latitude = new(35.0);
            SexagesimalAngle longitude = new(-105.0);
            HorizontalCoordinates refracted = AtmosphericRefraction.Correct(new HorizontalCoordinates(20.0, 140.0, 23.4));

            EquatorialCoordinates equatorial = refracted.ToEquatorialCoordinates(moment, latitude, longitude);
            HorizontalCoordinates roundTrip = new(moment, latitude, longitude, equatorial);

            Assert.Equal((double)refracted.h, (double)roundTrip.h, 10);
            Assert.Equal((double)refracted.A, (double)roundTrip.A, 10);
        }

        [Theory]
        [InlineData(double.NaN, 1010.0, 10.0)]
        [InlineData(-1.01, 1010.0, 10.0)]
        [InlineData(90.01, 1010.0, 10.0)]
        [InlineData(10.0, -1.0, 10.0)]
        [InlineData(10.0, 1010.0, -273.15)]
        public void AtmosphericRefraction_RejectsInvalidInputs(double altitude, double pressure, double temperature)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                AtmosphericRefraction.CalculateCorrectionDegrees(altitude, pressure, temperature));
        }

        [Fact]
        public void TopocentricParallax_ZeroParallaxIsAnIdentityTransform()
        {
            EquatorialCoordinates geocentric = new(new SexagesimalAngle(-12.5), new RightAscension(120.0), new Degrees(23.4));

            EquatorialCoordinates topocentric = TopocentricParallax.ToTopocentric(
                geocentric,
                new Moment(2024, 1, 1, 0, 0),
                new Degrees(45.0),
                new Degrees(-75.0),
                100.0,
                new Degrees(0.0));

            Assert.Equal(geocentric.α.ToDecimalDegrees(), topocentric.α.ToDecimalDegrees());
            Assert.Equal((double)geocentric.δ, (double)topocentric.δ);
            Assert.Equal((double)geocentric.ε, (double)topocentric.ε);
        }

        [Fact]
        public void TopocentricParallax_RejectsInvalidMoment()
        {
            EquatorialCoordinates position = new(new SexagesimalAngle(0.0), new RightAscension(0.0), new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() => TopocentricParallax.ToTopocentric(
                position,
                default,
                new Degrees(0.0),
                new Degrees(0.0),
                0.0,
                new Degrees(0.1)));
        }

        [Fact]
        public void TopocentricParallax_ShiftsMoreForLargerParallax()
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            double rightAscension = (double)new SiderealTime(moment).GreenwichMean + 90.0;
            EquatorialCoordinates geocentric = new(new SexagesimalAngle(0.0), new RightAscension(rightAscension), new Degrees(23.4));

            EquatorialCoordinates smallerParallax = TopocentricParallax.ToTopocentric(
                geocentric, moment, new Degrees(0.0), new Degrees(0.0), 0.0, new Degrees(0.5));
            EquatorialCoordinates largerParallax = TopocentricParallax.ToTopocentric(
                geocentric, moment, new Degrees(0.0), new Degrees(0.0), 0.0, new Degrees(1.0));
            double smallerShift = Math.Abs(SignedAngleDifference(smallerParallax.α.ToDecimalDegrees(), geocentric.α.ToDecimalDegrees()));
            double largerShift = Math.Abs(SignedAngleDifference(largerParallax.α.ToDecimalDegrees(), geocentric.α.ToDecimalDegrees()));

            Assert.True(smallerShift > 0.0);
            Assert.True(largerShift > smallerShift);
        }

        [Fact]
        public void TopocentricParallax_ApparentCoordinatesUseApparentSiderealTime()
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            SiderealTime siderealTime = new(moment);
            double rightAscension = (double)siderealTime.GreenwichApparent - 90.0;
            EquatorialCoordinates geocentric = new(
                new SexagesimalAngle(0.0), new RightAscension(rightAscension), new Degrees(23.4));

            EquatorialCoordinates apparent = TopocentricParallax.ToTopocentricApparent(
                geocentric, moment, new Degrees(0), new Degrees(0), 0, new Degrees(30));
            EquatorialCoordinates mean = TopocentricParallax.ToTopocentric(
                geocentric, moment, new Degrees(0), new Degrees(0), 0, new Degrees(30));

            double correction = Math.Atan2(-0.5, 1) * 180 / Math.PI;
            Assert.Equal(correction, SignedAngleDifference(apparent.α.ToDecimalDegrees(), rightAscension), 10);
            Assert.True(Math.Abs(SignedAngleDifference(apparent.α.ToDecimalDegrees(), mean.α.ToDecimalDegrees())) > 0.00001);
        }

        [Theory]
        [InlineData(-90.01, 0.0, 0.0, 0.1)]
        [InlineData(90.01, 0.0, 0.0, 0.1)]
        [InlineData(0.0, 180.01, 0.0, 0.1)]
        [InlineData(0.0, 0.0, double.NaN, 0.1)]
        [InlineData(0.0, 0.0, 0.0, 90.0)]
        public void TopocentricParallax_RejectsInvalidObserverOrParallax(
            double latitude,
            double longitude,
            double elevation,
            double parallax)
        {
            EquatorialCoordinates position = new(new SexagesimalAngle(0.0), new RightAscension(0.0), new Degrees(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(() => TopocentricParallax.ToTopocentric(
                position,
                new Moment(2024, 1, 1, 0, 0),
                new Degrees(latitude),
                new Degrees(longitude),
                elevation,
                new Degrees(parallax)));
        }

        [Fact]
        public void TopocentricDistance_AccountsForObserverPositionAlongLineOfSight()
        {
            Moment moment = new(2024, 1, 1, 0, 0);
            EquatorialCoordinates position = new(
                new SexagesimalAngle(0.0),
                new RightAscension((double)new SiderealTime(moment).GreenwichMean),
                new Degrees(0.0));

            AstronomicalUnits topocentricDistance = TopocentricConverter.ToTopocentricDistance(
                new AstronomicalUnits(1.0),
                position,
                moment,
                new Degrees(0.0),
                new Degrees(0.0),
                0.0);

            double expected = 1.0 - (6378137.0 / 149597870700.0);
            Assert.Equal(expected, (double)topocentricDistance, 11);
        }

        [Fact]
        public void TopocentricAngularDiameter_ScalesByInverseDistanceRatio()
        {
            Degrees result = TopocentricConverter.ToTopocentricAngularDiameter(
                new Degrees(2.0),
                new AstronomicalUnits(4.0),
                new AstronomicalUnits(2.0));

            Assert.Equal(4.0, (double)result);
        }

        [Theory]
        [InlineData(0.0, 0.0, 0.0, 0.0)]
        [InlineData(0.0, 0.0, 90.0, 90.0)]
        [InlineData(0.0, 90.0, 90.0, 90.0)]
        [InlineData(0.0, 0.0, 180.0, 180.0)]
        public void TopocentricElongation_UsesSphericalCoordinateSeparation(
            double firstRightAscension,
            double firstDeclination,
            double sunRightAscension,
            double expectedSeparation)
        {
            EquatorialCoordinates body = new(
                new SexagesimalAngle(firstDeclination),
                new RightAscension(firstRightAscension),
                new Degrees(0.0));
            EquatorialCoordinates sun = new(
                new SexagesimalAngle(0.0),
                new RightAscension(sunRightAscension),
                new Degrees(0.0));

            Degrees elongation = TopocentricConverter.ToTopocentricElongation(body, sun);

            Assert.Equal(expectedSeparation, (double)elongation, 10);
        }

        private static double SignedAngleDifference(double first, double second)
        {
            double difference = (first - second + 180.0) % 360.0;
            if (difference < 0.0)
            {
                difference += 360.0;
            }

            return difference - 180.0;
        }
    }
}
