using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    public struct Nutation
    {
        /// <summary>
        /// Nutation in Longitude
        /// </summary>
        public SexagesimalAngle ΔΨ { get; set; }
        
        /// <summary>
        /// Nutation in Obliquity
        /// </summary>
        public SexagesimalAngle Δε { get; set; }
        
        /// <summary>
        /// Obliquity of the Ecliptic
        /// </summary>
        public SexagesimalAngle ε { get; set; }
    }
}
