using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class EquinoxSolsticeCalculatorTests
    {
        [Theory]
        [InlineData(1962, SeasonalEventType.SummerSolstice, 6, 21, 21, 24)]
        [InlineData(2024, SeasonalEventType.VernalEquinox, 3, 20, 3, 6)]
        [InlineData(2024, SeasonalEventType.SummerSolstice, 6, 20, 20, 51)]
        [InlineData(2024, SeasonalEventType.AutumnalEquinox, 9, 22, 12, 44)]
        [InlineData(2024, SeasonalEventType.WinterSolstice, 12, 21, 9, 21)]
        [InlineData(2000, SeasonalEventType.VernalEquinox, 3, 20, 7, 35)]
        [InlineData(2000, SeasonalEventType.SummerSolstice, 6, 21, 1, 48)]
        [InlineData(2000, SeasonalEventType.AutumnalEquinox, 9, 22, 17, 27)]
        [InlineData(2000, SeasonalEventType.WinterSolstice, 12, 21, 13, 37)]
        public void Calculate_Year_ReturnsEventsNearReferenceTimes(
            int year,
            SeasonalEventType type,
            int month,
            int day,
            int hour,
            int minute)
        {
            IReadOnlyList<SeasonalEvent> events = EquinoxSolsticeCalculator.Calculate(year);

            Assert.Equal(4, events.Count);
            SeasonalEvent result = Assert.Single(events.Where(e => e.Type == type));
            var reference = new Moment(year, month, day, hour, minute);
            double differenceMinutes = Math.Abs(result.EventMoment.JDE - reference.JDE) * 1440.0;

            Assert.InRange(differenceMinutes, 0.0, 2.0);
        }

        [Fact]
        public void Calculate_Year_ReturnsAllEventsInChronologicalOrder()
        {
            IReadOnlyList<SeasonalEvent> events = EquinoxSolsticeCalculator.Calculate(2024);

            Assert.Equal(
                new[]
                {
                    SeasonalEventType.VernalEquinox,
                    SeasonalEventType.SummerSolstice,
                    SeasonalEventType.AutumnalEquinox,
                    SeasonalEventType.WinterSolstice
                },
                events.Select(e => e.Type));
            Assert.Equal(
                events.OrderBy(e => e.EventMoment.JDE).Select(e => e.EventMoment.JDE),
                events.Select(e => e.EventMoment.JDE));
        }

        [Fact]
        public void Calculate_Range_IncludesEventsOnBothBoundsWithoutDuplicates()
        {
            IReadOnlyList<SeasonalEvent> yearEvents = EquinoxSolsticeCalculator.Calculate(2024);
            SeasonalEvent startEvent = yearEvents[1];
            SeasonalEvent endEvent = EquinoxSolsticeCalculator.Calculate(2025)[0];
            SeasonalEvent[] expected = yearEvents.Skip(1).Concat(new[] { endEvent }).ToArray();

            IReadOnlyList<SeasonalEvent> events = EquinoxSolsticeCalculator.Calculate(
                startEvent.EventMoment,
                endEvent.EventMoment);

            Assert.Equal(expected, events);
        }

        [Fact]
        public void Calculate_RangeWithSameStartAndEnd_ReturnsBoundaryEventOnce()
        {
            SeasonalEvent expected = EquinoxSolsticeCalculator.Calculate(2024)[0];

            IReadOnlyList<SeasonalEvent> events = EquinoxSolsticeCalculator.Calculate(
                expected.EventMoment,
                expected.EventMoment);

            Assert.Equal(new[] { expected }, events);
        }

        [Fact]
        public void Calculate_EndBeforeStart_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                EquinoxSolsticeCalculator.Calculate(
                    new Moment(2024, 2, 1),
                    new Moment(2024, 1, 1)));
        }

        [Theory]
        [InlineData(-1001)]
        [InlineData(3001)]
        public void Calculate_YearOutsideSupportedRange_ThrowsArgumentOutOfRangeException(int year)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => EquinoxSolsticeCalculator.Calculate(year));
        }
    }
}
