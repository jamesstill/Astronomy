using SquareWidget.Astronomy.Core.Models;
using SquareWidget.Astronomy.Core.CelestialObjects.Planets;
using SquareWidget.Astronomy.Core.UnitsOfMeasure;

namespace SquareWidget.Astronomy.Core.Tests
{
    public class NutationTests
    {
        [Fact]
        public void Test_Nutation_1987_Apr_10()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(1987, 4, 10);
            Moment moment = new(datetime);
            Earth earth = new(moment);
            Nutation n = earth.Nutation;

            Assert.True(n.ΔΨ.IsNegative);
            Assert.Equal(3.78096122, n.ΔΨ.Seconds, tolerance);
            Assert.Equal(9.44544603, n.Δε.Seconds, tolerance);
            Assert.Equal(23, n.ε.Degrees);
            Assert.Equal(26, n.ε.Minutes);
            Assert.Equal(36.81360997, n.ε.Seconds, 3);
        }

        [Fact]
        public void Test_Nutation_2024_Jan_11()
        {
            double tolerance = 0.0001;
            DateTime datetime = new(2024, 1, 11);
            Moment moment = new(datetime);
            Earth earth = new(moment);
            Nutation n = earth.Nutation;

            Assert.True(n.ΔΨ.IsNegative);
            Assert.Equal(4.89973587, n.ΔΨ.Seconds, tolerance);
            Assert.Equal(8.01648983, n.Δε.Seconds, tolerance);
            Assert.Equal(23, n.ε.Degrees);
            Assert.Equal(26, n.ε.Minutes);
            Assert.Equal(18.16953452, n.ε.Seconds, 3);
        }
    }
}