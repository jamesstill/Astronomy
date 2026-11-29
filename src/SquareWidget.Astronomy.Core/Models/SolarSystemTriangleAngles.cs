using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// The interior angles of a Sun-Earth-body triangle, identified by their vertices.
    /// </summary>
    public readonly struct SolarSystemTriangleAngles
    {
        internal SolarSystemTriangleAngles(Degrees sunVertexAngle, Degrees earthVertexAngle, Degrees bodyVertexAngle)
        {
            SunVertexAngle = sunVertexAngle;
            EarthVertexAngle = earthVertexAngle;
            BodyVertexAngle = bodyVertexAngle;
        }

        /// <summary>The interior angle at the Sun, ∠ESB.</summary>
        public Degrees SunVertexAngle { get; }

        /// <summary>The interior angle at Earth, ∠SEB (geocentric elongation).</summary>
        public Degrees EarthVertexAngle { get; }

        /// <summary>The interior angle at the body, ∠SBE (phase angle).</summary>
        public Degrees BodyVertexAngle { get; }
    }
}
