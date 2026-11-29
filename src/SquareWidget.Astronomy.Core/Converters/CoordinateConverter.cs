using ASCOM.Tools;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Converters
{
    public static class CoordinateConverter
    {
        public static GalacticCoordinates ToGalacticCoordinates(EquatorialCoordinates equatorialCoordinates)
        {
            Radians rightAscension = equatorialCoordinates.α.ToDegrees().ToRadians();
            Radians declination = equatorialCoordinates.δ.ToRadians();

            double galacticLongitude = 0;
            double galacticLatitude = 0;
            Sofa.Icrs2g(rightAscension, declination, ref galacticLongitude, ref galacticLatitude);

            var longitude = new SexagesimalAngle(new Radians(galacticLongitude).ToDegrees().ToReducedAngle());
            var latitude = new SexagesimalAngle(new Radians(galacticLatitude).ToDegrees());

            return new GalacticCoordinates(longitude, latitude);
        }

        public static EquatorialCoordinates ToEquatorialCoordinates(GalacticCoordinates galacticCoordinates)
        {
            Radians longitude = galacticCoordinates.Longitude.ToRadians();
            Radians latitude = galacticCoordinates.Latitude.ToRadians();
            double rightAscension = 0;
            double declination = 0;
            Sofa.G2icrs(longitude, latitude, ref rightAscension, ref declination);
            Degrees rightAscensionDegrees = new Radians(rightAscension).ToDegrees().ToReducedAngle();
            RightAscension α = new RightAscension(rightAscensionDegrees);
            SexagesimalAngle δ = new SexagesimalAngle(new Radians(declination).ToDegrees());
            return new EquatorialCoordinates(δ, α, new Degrees(23.4392911));
        }
    }
}
