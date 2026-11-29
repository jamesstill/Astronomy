using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    public class GeocentricPosition
    {
        /// <summary>
        /// Geocentric ecliptical coordinates λ and β
        /// </summary>
        public EclipticalCoordinates EclipticalCoordinates { get; set; }

        /// <summary>
        /// Geocentric equatorial coordinates α and δ
        /// </summary>
        public EquatorialCoordinates EquatorialCoordinates { get; set; }

        /// <summary>
        /// True distance from Earth in AU
        /// </summary>
        public AstronomicalUnits Δt { get; set; }

        /// <summary>
        /// Apparent distance from Earth in AU after adjusting for planetary aberration
        /// </summary>
        public AstronomicalUnits Δa { get; set; }
    }
}
