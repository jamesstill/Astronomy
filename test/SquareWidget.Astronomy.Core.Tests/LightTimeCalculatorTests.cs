using SquareWidget.Astronomy.Core.Calculators;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class LightTimeCalculatorTests
    {
        [Fact]
        public void CalculateLightTime_OneAstronomicalUnit_UsesStandardConstant()
        {
            LightTime lightTime = LightTimeCalculator.CalculateLightTime(new AstronomicalUnits(1.0));

            Assert.InRange(Math.Abs(lightTime.TotalSeconds - LightTime.SecondsPerAstronomicalUnit), 0.0, 0.0000001);
        }

        [Theory]
        [InlineData(0.00256955529, 1.27, 1.30)]
        [InlineData(0.387, 190.0, 196.0)]
        [InlineData(0.723, 355.0, 367.0)]
        [InlineData(1.524, 750.0, 770.0)]
        [InlineData(5.204, 2550.0, 2645.0)]
        [InlineData(30.07, 14900.0, 15150.0)]
        public void CalculateLightTime_RepresentativeSolarSystemDistances_ReturnsExpectedScale(
            double distanceAu,
            double minimumSeconds,
            double maximumSeconds)
        {
            LightTime lightTime = LightTimeCalculator.CalculateLightTime(new AstronomicalUnits(distanceAu));

            Assert.InRange(lightTime.TotalSeconds, minimumSeconds, maximumSeconds);
        }

        [Theory]
        [InlineData(0.00256955529)]
        [InlineData(0.387)]
        [InlineData(0.723)]
        [InlineData(1.524)]
        [InlineData(5.204)]
        [InlineData(30.07)]
        public void CalculateApparentDistance_LightTimeRoundTrip_PreservesDistance(double distanceAu)
        {
            AstronomicalUnits trueDistance = new(distanceAu);
            LightTime lightTime = LightTimeCalculator.CalculateLightTime(trueDistance);

            AstronomicalUnits apparentDistance = LightTimeCalculator.CalculateApparentDistance(trueDistance, lightTime);

            Assert.InRange(Math.Abs((double)apparentDistance - distanceAu), 0.0, 1e-9);
        }

        [Fact]
        public void CalculateApparentDistance_NegativeLightTime_ThrowsArgumentOutOfRangeException()
        {
            LightTime negativeLightTime = new(new AstronomicalUnits(-1.0));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LightTimeCalculator.CalculateApparentDistance(new AstronomicalUnits(1.0), negativeLightTime));
        }

        [Fact]
        public void CalculateRetardedMoment_SubtractsLightTimeFromObservationEpoch()
        {
            Moment observationMoment = new(2024, 1, 1, 0, 0, 0, 0);
            LightTime lightTime = LightTimeCalculator.CalculateLightTime(new AstronomicalUnits(1.0));

            Moment retardedMoment = LightTimeCalculator.CalculateRetardedMoment(
                observationMoment,
                new AstronomicalUnits(1.0));
            double actualDelaySeconds = (observationMoment.JDE - retardedMoment.JDE) * 86400.0;

            Assert.InRange(Math.Abs(actualDelaySeconds - lightTime.TotalSeconds), 0.0, 0.001);
        }

        [Theory]
        [InlineData(-1.0)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void CalculateLightTime_InvalidDistance_ThrowsArgumentOutOfRangeException(double distanceAu)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LightTimeCalculator.CalculateLightTime(new AstronomicalUnits(distanceAu)));
        }
    }
}
