using System;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;
using ASCOM.Tools;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets.MeanOrbitalElements;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets.SphericalLBRCoordinates;

namespace SquareWidget.Astronomy.Core.CelestialObjects.Planets
{
    public class Earth : Planet
    {
        public const double EquatorialRadiusMeters = 6378137.0;
        public const double Flattening = 1.0 / 298.257223563;

        public Earth(Moment moment) : base(moment)
        {
            OrbitalElements = OrbitalElementsBuilder.Create(this);
            SphericalCoordinates = SphericalCoordinatesBuilder.Create(this);
        }

        /// <summary>
        /// Mean anomaly of the Earth
        /// </summary>
        public Degrees MeanAnomaly
        {
            get
            {
                double M = 357.529 + 0.9856003 * Moment.DayD;
                return new Degrees(M).ToReducedAngle();
            }
        }

        /// <summary>
        /// Equation of Center
        /// </summary>
        public Degrees EquationOfCenter
        {
            get
            {
                Radians M = MeanAnomaly.ToRadians();
                double C = 1.915 * Math.Sin(M) + 0.020 * Math.Sin(2 * M);
                return new Degrees(C);
            }
        }


        /// <summary>
        /// Return the eccentricity (e) of the Earth's orbit following Jean Meeus, Astronomical 
        /// Algorithms (25.4). Eccentricity is a dimensionless parameter in the interval [0, 1)  
        /// </summary>
        public double OrbitalEccentricity
        {
            get
            {
                double T = Moment.T;
                double e = 0.016708634 - (0.000042037 * T) - (0.0000001267 * T * T);
                return e;
            }
        }

        /// <summary>
        /// Radius Vector of the Earth
        /// </summary>
        public AstronomicalUnits RadiusVector
        {
            get
            {
                Radians M = MeanAnomaly.ToRadians();
                double R = 1.00014 - 0.01671 * Math.Cos(M) - 0.00014 * Math.Cos(2 * M);
                return new AstronomicalUnits(R);
            }
        }

        /// <summary>
        /// Mean obliquity of the ecliptic (ε₀) using the IAU 2006 precession model.
        /// </summary>
        public Radians MeanObliquity
        {
            get
            {
                Moment tt = Moment.ToTerrestrialTime();
                double date1 = Math.Floor(tt.JDE);
                double date2 = tt.JDE - date1;

                return new Radians(Sofa.Obl06(date1, date2));
            }
        }

        /// <summary>
        /// Short-term oscillation in tilt and longitude using IAU 2000B model
        /// </summary>
        public Nutation Nutation
        {
            get
            {
                Moment tt = Moment.ToTerrestrialTime();
                double date1 = Math.Floor(tt.JDE);
                double date2 = tt.JDE - date1;
                double dpsi = 0.0;
                double deps = 0.0;

                Sofa.Nut06a(date1, date2, ref dpsi, ref deps);

                // Convert radians to decimal degrees
                double longitude = dpsi * (180.0 / Math.PI);
                double obliquity = deps * (180.0 / Math.PI);

                SexagesimalAngle ΔΨ = new(longitude);
                SexagesimalAngle Δε = new(obliquity);

                double e = MeanObliquity.ToDegrees() + Δε.ToDecimalDegrees();
                SexagesimalAngle ε = new(e);

                return new Nutation
                {
                    ΔΨ = ΔΨ,
                    Δε = Δε,
                    ε = ε
                };
            }
        }
    }
}
