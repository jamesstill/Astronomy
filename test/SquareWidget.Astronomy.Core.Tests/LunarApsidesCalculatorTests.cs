using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class LunarApsidesCalculatorTests
    {
        // Reference distances are rounded kilometers; local Salem times are converted to UTC.
        [Fact]
        public void Calculate_January2024_MatchesReferencePerigeeAndApogees()
        {
            IReadOnlyList<LunarApsidePassage> passages = LunarApsidesCalculator.Calculate(
                new Moment(2024, 1, 1, 0, 0),
                new Moment(2024, 2, 1, 0, 0));

            Assert.Equal(3, passages.Count);
            Assert.Equal(LunarApsideType.Apogee, passages[0].Type);
            AssertReferencePassage(passages[0], new DateTime(2024, 1, 1, 15, 28, 0), 404_909.0, 10.0);
            Assert.Equal(LunarApsideType.Perigee, passages[1].Type);
            AssertReferencePassage(passages[1], new DateTime(2024, 1, 13, 10, 34, 0), 362_267.0, 10.0);
            Assert.Equal(LunarApsideType.Apogee, passages[2].Type);
            AssertReferencePassage(passages[2], new DateTime(2024, 1, 29, 8, 14, 0), 405_777.0, 10.0);
        }

        [Fact]
        public void Calculate_May2021Perigee_MatchesReferencePassage()
        {
            IReadOnlyList<LunarApsidePassage> passages = LunarApsidesCalculator.Calculate(
                new Moment(2021, 5, 25, 0, 0),
                new Moment(2021, 5, 27, 0, 0));
            LunarApsidePassage perigee = Assert.Single(passages);

            Assert.Equal(LunarApsideType.Perigee, perigee.Type);
            AssertReferencePassage(perigee, new DateTime(2021, 5, 26, 1, 52, 0), 357_311.0, 10.0);
        }

        [Fact]
        public void Calculate_MultipleYears_ReturnsAlternatingPassagesInChronologicalOrder()
        {
            Moment start = new(2023, 12, 1, 0, 0);
            Moment end = new(2025, 2, 1, 0, 0);
            IReadOnlyList<LunarApsidePassage> passages = LunarApsidesCalculator.Calculate(start, end);

            Assert.True(passages.Count > 30);
            Assert.Equal(passages.OrderBy(passage => passage.PassageMoment.JDE).Select(passage => passage.PassageMoment.JDE),
                passages.Select(passage => passage.PassageMoment.JDE));
            Assert.All(passages, passage =>
            {
                Assert.InRange(passage.PassageMoment.JDE, start.JDE, end.JDE);
                Assert.True(double.IsFinite(passage.Distance));
                Assert.InRange(passage.Distance.ToKilometers(), 350_000.0, 410_000.0);
            });

            for (int i = 1; i < passages.Count; i++)
            {
                Assert.NotEqual(passages[i - 1].Type, passages[i].Type);
                Assert.InRange(passages[i].PassageMoment.JDE - passages[i - 1].PassageMoment.JDE, 10.0, 17.0);
            }
        }

        [Fact]
        public void Calculate_EventAtInclusiveBoundary_IsReturnedOnce()
        {
            IReadOnlyList<LunarApsidePassage> broadSearch = LunarApsidesCalculator.Calculate(
                new Moment(2024, 1, 1, 0, 0),
                new Moment(2024, 1, 10, 0, 0));
            LunarApsidePassage passage = Assert.Single(broadSearch);

            IReadOnlyList<LunarApsidePassage> boundarySearch = LunarApsidesCalculator.Calculate(
                passage.PassageMoment,
                passage.PassageMoment);

            LunarApsidePassage boundaryPassage = Assert.Single(boundarySearch);
            Assert.Equal(passage.Type, boundaryPassage.Type);
            Assert.Equal(passage.PassageMoment, boundaryPassage.PassageMoment);
            Assert.Equal((double)passage.Distance, (double)boundaryPassage.Distance);
        }

        [Fact]
        public void Calculate_EndBeforeStart_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LunarApsidesCalculator.Calculate(
                    new Moment(2024, 2, 1, 0, 0),
                    new Moment(2024, 1, 1, 0, 0)));
        }

        private static void AssertReferencePassage(
            LunarApsidePassage passage,
            DateTime referenceMoment,
            double referenceDistanceKilometers,
            double distanceToleranceKilometers)
        {
            DateTime moment = passage.PassageMoment.ToDateTime();
            Assert.InRange(Math.Abs((moment - referenceMoment).TotalMinutes), 0.0, 10.0);
            double distanceKilometers = passage.Distance.ToKilometers();
            Assert.InRange(Math.Abs(distanceKilometers - referenceDistanceKilometers), 0.0, distanceToleranceKilometers);
        }
    }
}
