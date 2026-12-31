namespace SquareWidget.Astronomy.Core.Models
{
    /// <summary>
    /// Describes horizon-crossing behavior during the requested calculation interval.
    /// </summary>
    public enum HorizonCrossingState
    {
        /// <summary>At least one rise or set occurred, or the interval does not establish a continuous side of the horizon.</summary>
        Normal,

        /// <summary>No rise or set occurred, and the body remained above the selected horizon throughout the interval.</summary>
        Circumpolar,

        /// <summary>No rise or set occurred, and the body remained below the selected horizon throughout the interval.</summary>
        NeverRises
    }
}
