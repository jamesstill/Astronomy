using ASCOM.Tools;
using SquareWidget.Astronomy.Core.Converters;
using System;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    /// <summary>
    /// Struct to hold ecliptic longitude and latitude. Longitude λ should be corrected
    /// to required degree range [0, 360] and latitude β should be +/- 90.
    /// </summary>
    public readonly struct EclipticalCoordinates
    {
        public readonly Radians λ;
        public readonly Radians β;
        public readonly Radians ε;

        public EclipticalCoordinates(Radians λ, Radians β, Radians ε)
        {
            this.λ = λ;
            this.β = β;
            this.ε = ε;
        }

        public EclipticalCoordinates(Degrees λ, Degrees β, Degrees ε)
        {
            this.λ = λ.ToRadians();
            this.β = β.ToRadians();
            this.ε = ε.ToRadians();
        }

        public EclipticalCoordinates(EquatorialCoordinates ec)
        {
            Radians ε = ec.ε;
            Radians δ = ec.δ.ToRadians();
            Radians α = ec.α.ToDegrees().ToRadians();

            this.ε = ε;

            double[] equatorial = new double[3];
            Sofa.S2c(α, δ, equatorial);

            double[] ecliptical = new double[3];
            RotateEquatorialToEcliptical(equatorial, ε, ecliptical);

            double longitude = 0;
            double latitude = 0;
            Sofa.C2s(ecliptical, ref longitude, ref latitude);
            this.λ = new Radians(longitude);
            this.β = new Radians(latitude);
        }

        /// <summary>
        /// Transform coordinates from a date-of-date source Moment back to standard epoch J2000.0.
        /// </summary>
        /// <param name="sourceMoment"></param>
        /// <returns></returns>
        public EclipticalCoordinates ToJ2000(Moment sourceMoment) =>
            PrecessionConverter.ToJ2000(this, sourceMoment);

        /// <summary>
        /// Transform coordinates from standard epoch J2000.0 to the target Moment
        /// </summary>
        /// <param name="targetMoment"></param>
        /// <returns></returns>
        public EclipticalCoordinates ToDateOfDate(Moment targetMoment) =>
            PrecessionConverter.ToDateOfDate(this, targetMoment);

        public EquatorialCoordinates ToEquatorialCoordinates() 
        {
            double[] ecliptical = new double[3];
            Sofa.S2c(λ, β, ecliptical);

            double[] equatorial = new double[3];
            RotateEclipticalToEquatorial(ecliptical, ε, equatorial);

            double rightAscension = 0;
            double declination = 0;
            Sofa.C2s(equatorial, ref rightAscension, ref declination);

            Radians l = new(rightAscension);
            Radians b = new(declination);

            RightAscension α = new(l.ToDegrees().ToReducedAngle());
            SexagesimalAngle δ = new(b.ToDegrees());

            return new EquatorialCoordinates(δ, α, ε.ToDegrees());
        }

        private static void RotateEquatorialToEcliptical(double[] equatorial, Radians obliquity, double[] ecliptical)
        {
            double sin = Math.Sin(obliquity);
            double cos = Math.Cos(obliquity);

            ecliptical[0] = equatorial[0];
            ecliptical[1] = cos * equatorial[1] + sin * equatorial[2];
            ecliptical[2] = -sin * equatorial[1] + cos * equatorial[2];
        }

        private static void RotateEclipticalToEquatorial(double[] ecliptical, Radians obliquity, double[] equatorial)
        {
            double sin = Math.Sin(obliquity);
            double cos = Math.Cos(obliquity);

            equatorial[0] = ecliptical[0];
            equatorial[1] = cos * ecliptical[1] - sin * ecliptical[2];
            equatorial[2] = sin * ecliptical[1] + cos * ecliptical[2];
        }
    }
}
