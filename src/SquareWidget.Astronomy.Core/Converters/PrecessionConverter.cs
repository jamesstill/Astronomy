using SquareWidget.Astronomy.Core.UnitsOfMeasure;
using ASCOM.Tools;
using System;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;

namespace SquareWidget.Astronomy.Core.Converters
{
    /// <summary>
    /// Converts equatorial and ecliptical coordinates between <c>J2000.0</c> and
    /// date-of-date epochs using Terrestrial Time (<c>moment.ToTerrestrialTime()</c>)
    /// and shared precession/SOFA matrix routines.
    /// </summary>
    /// <remarks>
    /// J2000: An intertial frame defined by Earth's mean equator and vernal equinox on Jan 1, 2000 at 12:00 TT.
    /// 
    /// Mean of Date(MOD): Corrects for the long-term drift of Earth's rotation axis and orbital plane (precession) 
    /// from J2000 to the target date.
    /// 
    /// True of Date(TOD / Date of Date) : Corrects for the short-term period oscillations (nutation) on top of the 
    /// MOD frame to align with the true instantaneous equator and equinox.
    /// </remarks>
    public static class PrecessionConverter 
    {
        public static EquatorialCoordinates ToDateOfDate(EquatorialCoordinates j2000Coordinates, Moment targetMoment)
        {
            double[] input = ToEquatorialVector(j2000Coordinates);
            double[] output = new double[3];
            Sofa.Rxp(GetPrecessionNutationMatrix(targetMoment), input, output);

            Radians rightAscension;
            Radians declination;
            SphericalFromVector(output, out rightAscension, out declination);

            return new EquatorialCoordinates(
                new SexagesimalAngle(declination.ToDegrees()),
                new RightAscension(rightAscension.ToDegrees().ToReducedAngle()),
                new Earth(targetMoment).MeanObliquity.ToDegrees());
        }

        public static EquatorialCoordinates ToJ2000(EquatorialCoordinates dateOfDateCoordinates, Moment sourceMoment)
        {
            double[] input = ToEquatorialVector(dateOfDateCoordinates);
            double[] output = new double[3];
            Sofa.Rxp(Transpose(GetPrecessionNutationMatrix(sourceMoment)), input, output);

            Radians rightAscension;
            Radians declination;
            SphericalFromVector(output, out rightAscension, out declination);

            double jde = Moment.GetJ2000Moment().JDE;
            double[] obliquityDate = Moment.SplitJulianDate(jde);
            double radians = Sofa.Obl06(obliquityDate[0], obliquityDate[1]);

            return new EquatorialCoordinates(
                new SexagesimalAngle(declination.ToDegrees()),
                new RightAscension(rightAscension.ToDegrees().ToReducedAngle()),
                new Degrees(radians * (180.0 / Math.PI)));
        }

        public static EclipticalCoordinates ToDateOfDate(EclipticalCoordinates j2000Coordinates, Moment targetMoment)
        {
            EquatorialCoordinates equatorial = new(j2000Coordinates);
            EquatorialCoordinates dateOfDate = ToDateOfDate(equatorial, targetMoment);
            return new EclipticalCoordinates(dateOfDate);
        }

        public static EclipticalCoordinates ToJ2000(EclipticalCoordinates dateOfDateCoordinates, Moment sourceMoment)
        {
            EquatorialCoordinates equatorial = new(dateOfDateCoordinates);
            EquatorialCoordinates j2000 = ToJ2000(equatorial, sourceMoment);
            return new EclipticalCoordinates(j2000);
        }

        /// <summary>
        /// Sofa precession-nutation matrix using precession IAU 2006
        /// and nutation IAU 2000A
        /// </summary>
        /// <param name="moment">The moment for which to calculate the precession-nutation matrix.</param>
        /// <returns>A 3x3 precession-nutation matrix.</returns>
        private static double[] GetPrecessionNutationMatrix(Moment moment)
        {
            Moment tt = moment.ToTerrestrialTime();
            double[] date = Moment.SplitJulianDate(tt.JDE);
            double[] matrix = new double[9];
            Sofa.Pnm06a(date[0], date[1], matrix);
            return matrix;
        }

        private static double[] Transpose(double[] matrix)
        {
            return new[]
            {
                matrix[0], matrix[3], matrix[6],
                matrix[1], matrix[4], matrix[7],
                matrix[2], matrix[5], matrix[8]
            };
        }

        private static double[] ToEquatorialVector(EquatorialCoordinates coordinates)
        {
            Radians rightAscension = coordinates.α.ToDegrees().ToRadians();
            Radians declination = coordinates.δ.ToRadians();
            double[] vector = new double[3];
            Sofa.S2c(rightAscension, declination, vector);
            return vector;
        }

        private static void SphericalFromVector(double[] vector, out Radians rightAscension, out Radians declination)
        {
            double ra = 0;
            double dec = 0;
            Sofa.C2s(vector, ref ra, ref dec);
            rightAscension = new Radians(ra);
            declination = new Radians(dec);
        }
    }
}
