using System;
using ASCOM.Tools;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.Planets;

namespace SquareWidget.Astronomy.Core.UnitsOfMeasure
{
    /// <summary>
    /// Struct to calculate and hold sidereal time.
    /// </summary>
    public readonly struct SiderealTime
    {
        private readonly Moment _moment;

        /// <summary>
        /// Constructor for the sidereal time.
        /// </summary>
        /// <param name="moment">Moment in time</param>
        public SiderealTime(Moment moment)
        {
            _moment = moment;
        }

        /// <summary>
        /// Return the Greenwich Mean Sidereal Time (GMST) in degrees [0, 360).
        /// </summary>
        public Degrees GreenwichMean
        {
            get
            {
                double uta = Math.Floor(_moment.JDE);
                double utb = _moment.JDE - uta;
                Moment tt = _moment.ToTerrestrialTime();
                double tta = Math.Floor(tt.JDE);
                double ttb = tt.JDE - tta;

                Radians gmst = new(Sofa.Gmst06(uta, utb, tta, ttb));
                return gmst.ToDegrees().ToReducedAngle();
            }
        }

        /// <summary>
        /// Return the Greenwich Apparent Sidereal Time (GAST) in degrees [0, 360).
        /// </summary>
        public Degrees GreenwichApparent
        {
            get
            {
                double uta = Math.Floor(_moment.JDE);
                double utb = _moment.JDE - uta;
                Moment tt = _moment.ToTerrestrialTime();
                double tta = Math.Floor(tt.JDE);
                double ttb = tt.JDE - tta;

                Radians gast = new(Sofa.Gst06a(uta, utb, tta, ttb));
                return gast.ToDegrees().ToReducedAngle();
            }
        }

        /// <summary>
        /// Given the observer's longitude (L), return the observer's Local Mean Sidereal Time (LMST).
        /// </summary>
        public RightAscension ToLocalMean(SexagesimalAngle L)
        {
            Degrees result = new Degrees(GreenwichMean + L).ToReducedAngle();
            return new RightAscension(result);
        }

        /// <summary>
        /// Given the observer's longitude (L), return the observer's Local Apparent Sidereal Time (LAST).
        /// </summary>
        public RightAscension ToLocalApparent(SexagesimalAngle L)
        {
            Degrees result = new Degrees(GreenwichApparent + L).ToReducedAngle();
            return new RightAscension(result);
        }

        /// <summary>
        /// Given the observer's longitude (L) and the object's apparent equatorial coordinate for
        /// right ascension (α), return the local mean hour angle (H) in degrees [0, 360).
        /// H = GMST - L - α
        /// </summary>
        public Degrees ToHourAngle(SexagesimalAngle L, RightAscension α)
        {
            double h = GreenwichMean - L.ToDecimalDegrees() - α.ToDecimalDegrees();
            return new Degrees(h).ToReducedAngle();
        }
    }
}