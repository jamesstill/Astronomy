using SquareWidget.Astronomy.Core.UnitsOfMeasure;
using System;
using Xunit;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class GalacticCoordinatesTests
    {
        private const double Tolerance = 0.0001;

        [Theory]
        [InlineData(360.0, 0.0)]
        [InlineData(-90.0, 270.0)]
        [InlineData(450.0, 90.0)]
        public void Constructor_NormalizesLongitude(
            double longitudeDegrees,
            double expectedLongitudeDegrees)
        {
            GalacticCoordinates coordinates = new(
                new SexagesimalAngle(longitudeDegrees),
                new SexagesimalAngle(45.0));

            Assert.Equal(expectedLongitudeDegrees,
                coordinates.Longitude.ToDecimalDegrees(),
                12);
        }

        [Theory]
        [InlineData(-90.0)]
        [InlineData(90.0)]
        [InlineData(0.0)]
        public void Constructor_AcceptsLatitudeRangeBoundaries(
            double latitudeDegrees)
        {
            GalacticCoordinates coordinates = new(
                new SexagesimalAngle(180.0),
                new SexagesimalAngle(latitudeDegrees));

            Assert.Equal(latitudeDegrees,
                coordinates.Latitude.ToDecimalDegrees(),
                Tolerance);
        }

        [Theory]
        [InlineData(-90.0001)]
        [InlineData(90.0001)]
        public void Constructor_RejectsLatitudeOutsideValidRange(
            double latitudeDegrees)
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new GalacticCoordinates(
                    new SexagesimalAngle(0.0),
                    new SexagesimalAngle(latitudeDegrees)));

            Assert.Equal("latitude", exception.ParamName);
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Constructor_RejectsNonFiniteLongitude(double longitudeDegrees)
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new GalacticCoordinates(
                    new SexagesimalAngle(longitudeDegrees),
                    new SexagesimalAngle(0.0)));

            Assert.Equal("longitude", exception.ParamName);
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Constructor_RejectsNonFiniteLatitude(double latitudeDegrees)
        {
            ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
                () => new GalacticCoordinates(
                    new SexagesimalAngle(0.0),
                    new SexagesimalAngle(latitudeDegrees)));

            Assert.Equal("latitude", exception.ParamName);
        }

        [Fact]
        public void EquatorialConstructor_MapsGalacticCenterToZeroCoordinates()
        {
            EquatorialCoordinates equatorial = new(
                new SexagesimalAngle(-28, 56, 10.23),
                new RightAscension(17, 45, 37.2),
                new Degrees(23.4392911));

            GalacticCoordinates galactic = new(equatorial);

            Assert.Equal(0.0, galactic.Longitude.ToDecimalDegrees(), 0.001);
            Assert.Equal(0.0, galactic.Latitude.ToDecimalDegrees(), 0.001);
        }

        [Fact]
        public void GalacticToEquatorial_RoundTripsCoordinates()
        {
            EquatorialCoordinates original = new(
                new SexagesimalAngle(28, 1, 34.26),
                new RightAscension(7, 45, 18.946),
                new Degrees(23.4392911));

            GalacticCoordinates galactic = new(original);
            EquatorialCoordinates roundTrip =
                galactic.ToEquatorialCoordinates();

            Assert.Equal(original.α.ToDecimalDegrees(),
                roundTrip.α.ToDecimalDegrees(),
                Tolerance);
            Assert.Equal(original.δ.ToDecimalDegrees(),
                roundTrip.δ.ToDecimalDegrees(),
                Tolerance);
        }
    }
}