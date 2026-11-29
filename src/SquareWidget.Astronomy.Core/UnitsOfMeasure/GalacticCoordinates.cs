using SquareWidget.Astronomy.Core.Converters;
using System;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    public readonly struct GalacticCoordinates
    {
        public SexagesimalAngle Longitude { get; } // normalized to [0°, 360°)
        public SexagesimalAngle Latitude { get; }  // validated to [-90°, +90°]

        public GalacticCoordinates(SexagesimalAngle longitude, SexagesimalAngle latitude)
        {
            double longitudeDegrees = longitude.ToDecimalDegrees();
            double latitudeDegrees = latitude.ToDecimalDegrees();

            if (!double.IsFinite(longitudeDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be finite.");
            }

            if (!double.IsFinite(latitudeDegrees) || latitudeDegrees < -90.0 || latitudeDegrees > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be between -90 and 90 degrees.");
            }

            Longitude = new SexagesimalAngle(new Degrees(longitudeDegrees).ToReducedAngle());
            Latitude = latitude;
        }

        public GalacticCoordinates(EquatorialCoordinates equatorialCoordinates)
        {
            this = CoordinateConverter.ToGalacticCoordinates(equatorialCoordinates);
        }

        public EquatorialCoordinates ToEquatorialCoordinates() => CoordinateConverter.ToEquatorialCoordinates(this);
    }
}
