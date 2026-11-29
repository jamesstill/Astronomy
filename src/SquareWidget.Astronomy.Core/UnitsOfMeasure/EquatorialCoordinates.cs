using ASCOM.Tools;
using SquareWidget.Astronomy.Core.Converters;
using System;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    /// <summary>
    /// Struct to hold equatorial right ascension (α), declination (δ), and 
    /// the Earth's obliquity of the ecliptic (ε).
    /// </summary>
    public readonly struct EquatorialCoordinates
    {
        public readonly SexagesimalAngle δ;
        public readonly RightAscension α;
        public readonly Radians ε;

        public EquatorialCoordinates(SexagesimalAngle δ, RightAscension α, Degrees ε)
        {
            this.δ = δ;
            this.α = α;
            this.ε = ε.ToRadians();
        }

        public EquatorialCoordinates(EclipticalCoordinates ec)
        {
            Radians λ = ec.λ;
            Radians β = ec.β;
            Radians ε = ec.ε;

            this.ε = ε;

            double[] ecliptical = new double[3];
            Sofa.S2c(λ, β, ecliptical);

            double[] equatorial = new double[3];
            RotateEclipticalToEquatorial(ecliptical, ε, equatorial);

            double rightAscension = 0;
            double declination = 0;
            Sofa.C2s(equatorial, ref rightAscension, ref declination);

            Radians l = new(rightAscension);
            Radians b = new(declination);

            this.α = new RightAscension(l.ToDegrees().ToReducedAngle());
            this.δ = new SexagesimalAngle(b.ToDegrees());
        }

        /// <summary>
        /// Transform coordinates from a date-of-date source Moment back to standard epoch J2000.0.
        /// </summary>
        /// <param name="sourceMoment"></param>
        /// <returns></returns>
        public EquatorialCoordinates ToJ2000(Moment sourceMoment) => 
            PrecessionConverter.ToJ2000(this, sourceMoment);

        /// <summary>
        /// Transform coordinates from standard epoch J2000.0 to the target Moment
        /// </summary>
        /// <param name="targetMoment"></param>
        /// <returns></returns>
        public EquatorialCoordinates ToDateOfDate(Moment targetMoment) => 
            PrecessionConverter.ToDateOfDate(this, targetMoment);
         

        public EclipticalCoordinates ToΕclipticalCoordinates() 
        {
            Radians d = δ.ToRadians();
            Radians a = α.ToDegrees().ToRadians();

            double[] equatorial = new double[3];
            Sofa.S2c(a, d, equatorial);

            double[] ecliptical = new double[3];
            RotateEquatorialToEcliptical(equatorial, ε, ecliptical);

            double longitude = 0;
            double latitude = 0;
            Sofa.C2s(ecliptical, ref longitude, ref latitude);

            Radians λ = new(longitude);
            Radians β = new(latitude);

            return new EclipticalCoordinates(λ, β, ε);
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
