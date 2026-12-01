namespace SquareWidget.Astronomy.Core
{
    public enum PlanetaryApsideType
    {
        Perihelion,
        Aphelion
    }

    public static class PlanetName
    {
        public const string Mercury = "Mercury";
        public const string Venus = "Venus";
        public const string Earth = "Earth";
        public const string Mars = "Mars";
        public const string Jupiter = "Jupiter";
        public const string Saturn = "Saturn";
        public const string Uranus = "Uranus";
        public const string Neptune = "Neptune";
    }
    public static class PhaseName
    {
        public const string NewMoon = "New Moon";
        public const string FirstQuarter = "First Quarter";
        public const string FullMoon = "Full Moon";
        public const string LastQuarter = "Last Quarter";
    }

    public static class EclipseType
    {
        public const string Partial = "Partial";
        public const string Total = "Total";
        public const string Annular = "Annular";
        public const string Hybrid = "Hybrid";
        public const string Unknown = "Unknown";
    }
}
