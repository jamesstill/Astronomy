using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class LunarEclipseCalculatorTests
    {
        [Fact]
        public void Calculate_2022_ReturnsTwoTotalEclipsesWithCircumstances()
        {
            IReadOnlyList<LunarEclipseCircumstances> eclipses = LunarEclipseCalculator.Calculate(2022);

            Assert.Equal(2, eclipses.Count);
            Assert.All(eclipses, eclipse => Assert.Equal(LunarEclipseType.Total, eclipse.Type));

            LunarEclipseCircumstances mayEclipse = Assert.Single(eclipses.Where(e => e.MaximumEclipse.Month == 5));
            AssertNearUtc(new DateTime(2022, 5, 16, 4, 11, 0, DateTimeKind.Utc), mayEclipse.MaximumEclipse, 3);
            AssertNearUtc(new DateTime(2022, 5, 16, 1, 32, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.PenumbralBegin), 4);
            AssertNearUtc(new DateTime(2022, 5, 16, 2, 27, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.PartialBegin), 4);
            AssertNearUtc(new DateTime(2022, 5, 16, 3, 29, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.TotalBegin), 4);
            AssertNearUtc(new DateTime(2022, 5, 16, 4, 53, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.TotalEnd), 4);
            AssertNearUtc(new DateTime(2022, 5, 16, 5, 55, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.PartialEnd), 4);
            AssertNearUtc(new DateTime(2022, 5, 16, 6, 50, 0, DateTimeKind.Utc), Assert.IsType<Moment>(mayEclipse.PenumbralEnd), 4);
            Assert.InRange(mayEclipse.PenumbralMagnitude, 2.35, 2.40);
            Assert.InRange(mayEclipse.UmbralMagnitude, 1.39, 1.43);
        }

        [Fact]
        public void Calculate_2023_FindsPartialAndPenumbralEclipsesWithMissingPhases()
        {
            IReadOnlyList<LunarEclipseCircumstances> eclipses = LunarEclipseCalculator.Calculate(2023);

            LunarEclipseCircumstances penumbral = Assert.Single(eclipses.Where(e => e.MaximumEclipse.Month == 5));
            Assert.Equal(LunarEclipseType.Penumbral, penumbral.Type);
            AssertNearUtc(new DateTime(2023, 5, 5, 17, 22, 0, DateTimeKind.Utc), penumbral.MaximumEclipse, 5);
            AssertNearUtc(new DateTime(2023, 5, 5, 15, 14, 0, DateTimeKind.Utc), Assert.IsType<Moment>(penumbral.PenumbralBegin), 5);
            AssertNearUtc(new DateTime(2023, 5, 5, 19, 31, 0, DateTimeKind.Utc), Assert.IsType<Moment>(penumbral.PenumbralEnd), 5);
            Assert.Null(penumbral.PartialBegin);
            Assert.Null(penumbral.PartialEnd);
            Assert.Null(penumbral.TotalBegin);
            Assert.Null(penumbral.TotalEnd);
            Assert.InRange(penumbral.PenumbralMagnitude, 0.94, 0.99);
            Assert.True(penumbral.UmbralMagnitude <= 0.0);

            LunarEclipseCircumstances partial = Assert.Single(eclipses.Where(e => e.MaximumEclipse.Month == 10));
            Assert.Equal(LunarEclipseType.Partial, partial.Type);
            AssertNearUtc(new DateTime(2023, 10, 28, 20, 14, 0, DateTimeKind.Utc), partial.MaximumEclipse, 3);
            AssertNearUtc(new DateTime(2023, 10, 28, 19, 35, 0, DateTimeKind.Utc), Assert.IsType<Moment>(partial.PartialBegin), 5);
            AssertNearUtc(new DateTime(2023, 10, 28, 20, 52, 0, DateTimeKind.Utc), Assert.IsType<Moment>(partial.PartialEnd), 5);
            Assert.Null(partial.TotalBegin);
            Assert.Null(partial.TotalEnd);
            Assert.InRange(partial.UmbralMagnitude, 0.10, 0.15);
        }

        [Fact]
        public void Calculate_MomentRangeIncludesOnlyMaximumsWithinInclusiveBounds()
        {
            IReadOnlyList<LunarEclipseCircumstances> annual = LunarEclipseCalculator.Calculate(2022);
            Moment maximum = Assert.Single(annual.Where(e => e.MaximumEclipse.Month == 5)).MaximumEclipse;

            IReadOnlyList<LunarEclipseCircumstances> exactRange = LunarEclipseCalculator.Calculate(maximum, maximum);
            LunarEclipseCircumstances eclipse = Assert.Single(exactRange);
            Assert.Equal(maximum, eclipse.MaximumEclipse);

            Moment justAfterMaximum = new(maximum.ToDateTime().AddMilliseconds(1));
            Assert.Empty(LunarEclipseCalculator.Calculate(justAfterMaximum, justAfterMaximum));
        }

        private static void AssertNearUtc(DateTime expected, Moment actual, double toleranceMinutes)
        {
            double differenceMinutes = Math.Abs((actual.ToDateTime() - expected).TotalMinutes);
            Assert.InRange(differenceMinutes, 0.0, toleranceMinutes);
        }
    }
}
