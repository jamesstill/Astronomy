using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class PlanetaryApsidesCalculatorTests
    {
        [Fact]
        public void FindApsides_Earth2024_FindsReferencePerihelionAndAphelion()
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Earth,
                new Moment(2024, 1, 1, 0, 0),
                new Moment(2024, 7, 10, 0, 0));

            PlanetaryApsidePassage perihelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Perihelion));
            PlanetaryApsidePassage aphelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Aphelion));

            Assert.Equal(PlanetName.Earth, perihelion.PlanetName);
            Assert.InRange(Math.Abs((perihelion.PassageMoment.JDE - new Moment(2024, 1, 3, 0, 38).JDE) * 24.0), 0.0, 24.0);
            Assert.InRange(Math.Abs((double)perihelion.HeliocentricDistance - 0.983307), 0.0, 0.0001);

            Assert.Equal(PlanetName.Earth, aphelion.PlanetName);
            Assert.InRange(Math.Abs((aphelion.PassageMoment.JDE - new Moment(2024, 7, 5, 5, 6).JDE) * 24.0), 0.0, 24.0);
            Assert.InRange(Math.Abs((double)aphelion.HeliocentricDistance - 1.016725), 0.0, 0.0001);
            Assert.True(perihelion.PassageMoment.JDE < aphelion.PassageMoment.JDE);
        }

        [Fact]
        public void FindApsides_Mars2022_FindsReferencePerihelionAndAphelion()
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Mars,
                new Moment(2022, 5, 1, 0, 0),
                new Moment(2023, 8, 1, 0, 0));

            PlanetaryApsidePassage perihelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Perihelion));
            PlanetaryApsidePassage aphelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Aphelion));

            Assert.InRange(Math.Abs((perihelion.PassageMoment.JDE - new Moment(2022, 6, 21, 0, 0).JDE) * 24.0), 0.0, 48.0);
            Assert.InRange(Math.Abs((double)perihelion.HeliocentricDistance - 1.3814), 0.0, 0.001);
            Assert.True(Math.Abs((aphelion.PassageMoment.JDE - new Moment(2023, 5, 30, 0, 0).JDE) * 24.0) <= 72.0,
                $"Expected Mars aphelion near 2023-05-30, got {aphelion.PassageMoment} at {aphelion.HeliocentricDistance} AU.");
            Assert.InRange(Math.Abs((double)aphelion.HeliocentricDistance - 1.6660), 0.0, 0.001);
        }

        [Fact]
        public void FindApsides_Jupiter2017To2023_FindsReferencePassages()
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Jupiter,
                new Moment(2016, 1, 1, 0, 0),
                new Moment(2024, 1, 1, 0, 0));

            PlanetaryApsidePassage aphelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Aphelion));
            PlanetaryApsidePassage perihelion = Assert.Single(passages.Where(p => p.Type == PlanetaryApsideType.Perihelion));

            Assert.InRange(Math.Abs((aphelion.PassageMoment.JDE - new Moment(2017, 2, 17, 0, 0).JDE) * 24.0), 0.0, 48.0);
            Assert.InRange(Math.Abs((double)aphelion.HeliocentricDistance - 5.4565), 0.0, 0.002);
            Assert.InRange(Math.Abs((perihelion.PassageMoment.JDE - new Moment(2023, 1, 20, 0, 0).JDE) * 24.0), 0.0, 72.0);
            Assert.InRange(Math.Abs((double)perihelion.HeliocentricDistance - 4.9501), 0.0, 0.002);
        }

        [Fact]
        public void FindApsides_Uranus2009_FindsReferenceAphelion()
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Uranus,
                new Moment(2009, 1, 1, 0, 0),
                new Moment(2012, 1, 1, 0, 0));
            PlanetaryApsidePassage aphelion = Assert.Single(passages);

            Assert.Equal(PlanetaryApsideType.Aphelion, aphelion.Type);
            Assert.InRange(Math.Abs((aphelion.PassageMoment.JDE - new Moment(2009, 2, 27, 0, 0).JDE) * 24.0), 0.0, 14.0 * 24.0);
            Assert.InRange(Math.Abs((double)aphelion.HeliocentricDistance - 20.1), 0.0, 0.1);
        }

        [Fact]
        public void FindApsides_Neptune2042_FindsReferencePerihelion()
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Neptune,
                new Moment(2040, 1, 1, 0, 0),
                new Moment(2045, 1, 1, 0, 0));
            PlanetaryApsidePassage perihelion = Assert.Single(passages);

            Assert.Equal(PlanetaryApsideType.Perihelion, perihelion.Type);
            Assert.InRange(Math.Abs((perihelion.PassageMoment.JDE - new Moment(2042, 9, 6, 0, 0).JDE) * 24.0), 0.0, 14.0 * 24.0);
            Assert.InRange(Math.Abs((double)perihelion.HeliocentricDistance - 29.8), 0.0, 0.1);
        }

        [Fact]
        public void FindApsides_MultiplePlanets_ReturnsChronologicalPassagesWithoutDuplicates()
        {
            string[] planets = { PlanetName.Earth, PlanetName.Mars, PlanetName.Earth };
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                planets,
                new Moment(2024, 1, 1, 0, 0),
                new Moment(2024, 7, 10, 0, 0));

            Assert.Equal(3, passages.Count);
            Assert.Equal(passages.OrderBy(p => p.PassageMoment.JDE).Select(p => p.PassageMoment.JDE),
                passages.Select(p => p.PassageMoment.JDE));
            Assert.Equal(3, passages.Select(p => (p.PlanetName, p.Type, p.PassageMoment.JDE)).Distinct().Count());
        }

        [Fact]
        public void FindApsides_EventAtInclusiveBoundary_IsReturnedOnce()
        {
            IReadOnlyList<PlanetaryApsidePassage> broadSearch = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Earth,
                new Moment(2024, 1, 1, 0, 0),
                new Moment(2024, 1, 10, 0, 0));
            PlanetaryApsidePassage perihelion = Assert.Single(broadSearch);

            IReadOnlyList<PlanetaryApsidePassage> boundarySearch = PlanetaryApsidesCalculator.FindApsides(
                PlanetName.Earth,
                perihelion.PassageMoment,
                perihelion.PassageMoment);

            Assert.Contains(boundarySearch, passage =>
                passage.Type == PlanetaryApsideType.Perihelion
                && passage.PassageMoment == perihelion.PassageMoment);
        }

        [Theory]
        [InlineData(PlanetName.Mercury)]
        [InlineData(PlanetName.Venus)]
        [InlineData(PlanetName.Earth)]
        [InlineData(PlanetName.Mars)]
        [InlineData(PlanetName.Jupiter)]
        [InlineData(PlanetName.Saturn)]
        [InlineData(PlanetName.Uranus)]
        [InlineData(PlanetName.Neptune)]
        public void FindApsides_SupportedPlanets_ProducesValidDistanceWhenPassageOccurs(string planetName)
        {
            IReadOnlyList<PlanetaryApsidePassage> passages = PlanetaryApsidesCalculator.FindApsides(
                planetName,
                new Moment(2020, 1, 1, 0, 0),
                new Moment(2030, 1, 1, 0, 0));

            Assert.All(passages, passage =>
            {
                Assert.Equal(planetName, passage.PlanetName);
                Assert.True(double.IsFinite(passage.HeliocentricDistance));
                Assert.True((double)passage.HeliocentricDistance > 0.0);
            });
        }

        [Fact]
        public void FindApsides_EndBeforeStart_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PlanetaryApsidesCalculator.FindApsides(
                    PlanetName.Earth,
                    new Moment(2024, 2, 1, 0, 0),
                    new Moment(2024, 1, 1, 0, 0)));
        }

        [Fact]
        public void FindApsides_UnknownPlanet_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                PlanetaryApsidesCalculator.FindApsides(
                    "Pluto",
                    new Moment(2024, 1, 1, 0, 0),
                    new Moment(2024, 2, 1, 0, 0)));
        }
    }
}
