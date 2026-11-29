namespace SquareWidget.Astronomy.Core.Tests
{
    using global::SquareWidget.Astronomy.Core.UnitsOfMeasure;

    namespace SquareWidget.Astronomy.Core.Tests
    {
        public class EquatorialCoordinatesTests
        {
            private const double Tolerance = 0.0001;

            [Fact]
            public void Constructor_PreservesCoordinatesAndConvertsObliquityToRadians()
            {
                SexagesimalAngle declination = new(28, 1, 34.26);
                RightAscension rightAscension = new(7, 45, 18.946);
                Degrees obliquity = new(23.4392911);

                EquatorialCoordinates coordinates =
                    new(declination, rightAscension, obliquity);

                Assert.Equal(28.026183333333333, coordinates.δ.ToDecimalDegrees(), Tolerance);
                Assert.Equal(116.32894166666667, coordinates.α.ToDecimalDegrees(), Tolerance);
                Assert.Equal(obliquity.ToRadians(), coordinates.ε, Tolerance);
            }

            [Fact]
            public void EclipticalConstructor_ConvertsPolluxCoordinates()
            {
                EclipticalCoordinates ecliptical =
                    new(new Degrees(113.215630), new Degrees(6.684170), new Degrees(23.4392911));

                EquatorialCoordinates equatorial =
                    new EquatorialCoordinates(ecliptical);

                Assert.Equal(7, equatorial.α.Hours);
                Assert.Equal(45, equatorial.α.Minutes);
                Assert.Equal(18.946201, equatorial.α.Seconds, Tolerance);

                Assert.False(equatorial.δ.IsNegative);
                Assert.Equal(28, equatorial.δ.Degrees);
                Assert.Equal(1, equatorial.δ.Minutes);
                Assert.Equal(34.259254, equatorial.δ.Seconds, Tolerance);
                Assert.Equal(23.4392911, equatorial.ε.ToDegrees(), Tolerance);
            }

            [Fact]
            public void ToEclipticalCoordinates_RoundTripsPolluxCoordinates()
            {
                EquatorialCoordinates equatorial = new(
                    new SexagesimalAngle(28, 1, 34.26),
                    new RightAscension(7, 45, 18.946),
                    new Degrees(23.4392911));

                EclipticalCoordinates ecliptical =
                    equatorial.ToΕclipticalCoordinates();
                EquatorialCoordinates roundTrip =
                    ecliptical.ToEquatorialCoordinates();

                Assert.Equal(113.215630, ecliptical.λ.ToDegrees(), Tolerance);
                Assert.Equal(6.684170, ecliptical.β.ToDegrees(), Tolerance);
                Assert.Equal(23.4392911, ecliptical.ε.ToDegrees(), Tolerance);

                Assert.Equal(equatorial.α.ToDecimalDegrees(),
                    roundTrip.α.ToDecimalDegrees(), Tolerance);
                Assert.Equal(equatorial.δ.ToDecimalDegrees(),
                    roundTrip.δ.ToDecimalDegrees(), Tolerance);
                Assert.Equal(equatorial.ε.ToDegrees(),
                    roundTrip.ε.ToDegrees(), Tolerance);
            }

            [Fact]
            public void PrecessionRoundTrip_PreservesCoordinates()
            {
                Moment moment = new(new DateTime(2026, 6, 15, 12, 0, 0));
                EquatorialCoordinates original = new(
                    new SexagesimalAngle(-6, 43, 11.61),
                    new RightAscension(23, 9, 16.641),
                    new Degrees(23.4392911));

                EquatorialCoordinates dateOfDate =
                    original.ToDateOfDate(moment);
                EquatorialCoordinates roundTrip =
                    dateOfDate.ToJ2000(moment);

                Assert.Equal(original.α.ToDecimalDegrees(),
                    roundTrip.α.ToDecimalDegrees(), Tolerance);
                Assert.Equal(original.δ.ToDecimalDegrees(),
                    roundTrip.δ.ToDecimalDegrees(), Tolerance);
            }
        }
    }
}
