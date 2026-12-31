using GMap.NET;
using KursoviyProjectHirich;
using Xunit;

namespace ProLogic.Tests
{
    public class OrderLogicTests
    {
        [Fact]
        public void CalculateOrderDetails_ValidDistanceAndDriver_ReturnsPriceAndTimeWithRest()
        {
            var driver = new Driver { PricePerKm = 30, AverageSpeedKmH = 60 };

            // 360 км / 60 км/год = 6 год руху -> 1 перерва на 2 год -> 8 год 0 хв
            var (totalPrice, hours, minutes) = MainWindow.CalculateOrderDetails(360, driver);

            Assert.Equal(10800, totalPrice);
            Assert.Equal(8, hours);
            Assert.Equal(0, minutes);
        }

        [Fact]
        public void CalculateOrderDetails_ZeroDistance_ReturnsZeros()
        {
            var driver = new Driver { PricePerKm = 30, AverageSpeedKmH = 60 };

            var (totalPrice, hours, minutes) = MainWindow.CalculateOrderDetails(0, driver);

            Assert.Equal(0, totalPrice);
            Assert.Equal(0, hours);
            Assert.Equal(0, minutes);
        }

        [Theory]
        [InlineData("15,5", "50", false, false)]
        [InlineData("25", "50", true, false)]
        [InlineData("10", "90.5", false, true)]
        [InlineData("21", "86", true, true)]
        public void ValidateCargoParams_ChecksWeightAndVolumeLimits(
            string weight, string volume, bool expectedWeightExceeded, bool expectedVolumeExceeded)
        {
            var (weightExceeded, volumeExceeded) = MainWindow.ValidateCargoParams(weight, volume);

            Assert.Equal(expectedWeightExceeded, weightExceeded);
            Assert.Equal(expectedVolumeExceeded, volumeExceeded);
        }

        [Fact]
        public void GetDistanceInKm_SamePoint_ReturnsZero()
        {
            var point = new PointLatLng(50.4501, 30.5234);

            double distance = MainWindow.GetDistanceInKm(point, point);

            Assert.Equal(0, distance, precision: 3);
        }
    }
}