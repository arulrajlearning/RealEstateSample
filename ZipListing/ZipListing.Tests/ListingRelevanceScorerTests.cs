namespace ZipListing.Tests;

public sealed class ListingRelevanceScorerTests
{
    private readonly ListingRelevanceScorer _scorer = new();

    [Fact]
    public void CalculateScore_ReturnsOne_WhenPriceAndListingDateMatch()
    {
        var referenceDate = new DateOnly(2026, 12, 1);
        var listing = CreateListing(price: 300_000m, listedDate: referenceDate);

        var score = _scorer.CalculateScore(listing, 300_000m, referenceDate);

        Assert.Equal(1d, score);
    }

    [Fact]
    public void CalculateScore_WeightsBudgetAndRecencyScores()
    {
        var referenceDate = new DateOnly(2026, 12, 1);
        var listing = CreateListing(
            price: 250_000m,
            listedDate: referenceDate.AddDays(-30));

        var score = _scorer.CalculateScore(listing, 300_000m, referenceDate);
        var expected = (0.7d * (1d - (50_000d / 300_000d))) + (0.3d * Math.Exp(-1d));

        Assert.Equal(expected, score, precision: 10);
    }

    [Fact]
    public void CalculateScore_UsesZeroDaysOld_ForFutureListingDate()
    {
        var referenceDate = new DateOnly(2026, 12, 1);
        var listing = CreateListing(price: 300_000m, listedDate: referenceDate.AddDays(1));

        var score = _scorer.CalculateScore(listing, 300_000m, referenceDate);

        Assert.Equal(1d, score);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CalculateScore_Throws_WhenTargetBudgetIsNotPositive(decimal targetBudget)
    {
        var listing = CreateListing(price: 300_000m, listedDate: new DateOnly(2026, 12, 1));

        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => _scorer.CalculateScore(listing, targetBudget, new DateOnly(2026, 12, 1)));

        Assert.Equal("targetBudget", exception.ParamName);
    }

    private static Listing CreateListing(decimal price, DateOnly listedDate) =>
        new()
        {
            Id = "listing-1",
            Source = "test",
            Address = "1 Main Street",
            City = "Example City",
            State = "CA",
            Zip = "90000",
            Price = price,
            Bedrooms = 3,
            Bathrooms = 2,
            Sqft = 1500,
            Latitude = 34.05,
            Longitude = -118.25,
            ListedDate = listedDate,
            Status = "active"
        };
}
