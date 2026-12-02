using ZipListing.Controllers;

namespace ZipListing.Tests;

public sealed class WeatherForecastControllerTests
{
    [Fact]
    public void GetWeatherForecast_ReturnsFiveForecastsForUpcomingDays()
    {
        var controller = new WeatherForecastController();
        var today = DateOnly.FromDateTime(DateTime.Now);

        var forecasts = controller.GetWeatherForecast();

        Assert.Equal(5, forecasts.Length);
        Assert.Equal(
            Enumerable.Range(1, 5).Select(day => today.AddDays(day)),
            forecasts.Select(forecast => forecast.Date));
        Assert.All(forecasts, forecast =>
        {
            Assert.InRange(forecast.TemperatureC, -20, 54);
            Assert.False(string.IsNullOrWhiteSpace(forecast.Summary));
        });
    }
}
