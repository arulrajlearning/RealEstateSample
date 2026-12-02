using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ZipListing.Controllers;

namespace ZipListing.Tests;

public sealed class ListingsControllerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetListings_FiltersAndOrdersByRelevance()
    {
        var referenceDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var listings = new[]
        {
            CreateListing(
                id: "best-match",
                city: "Example City",
                price: 300_000m,
                bedrooms: 3,
                listedDate: referenceDate,
                description: "Quiet garden"),
            CreateListing(
                id: "second-match",
                city: "Example City",
                price: 280_000m,
                bedrooms: 2,
                listedDate: referenceDate.AddDays(-30),
                description: "Large GARDEN"),
            CreateListing(
                id: "wrong-city",
                city: "Other City",
                price: 300_000m,
                bedrooms: 3,
                listedDate: referenceDate,
                description: "Quiet garden")
        };
        var propertyListing = CreatePropertyListingMock(listings);
        var controller = CreateController(propertyListing.Object);
        using var cancellationSource = new CancellationTokenSource();

        var result = await controller.GetListings(
            cancellationSource.Token,
            minPrice: 200_000m,
            maxPrice: 400_000m,
            minBedrooms: 2,
            city: "example city",
            keyword: "gArDeN",
            targetBudget: 300_000m);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = JsonSerializer.SerializeToElement(okResult.Value, JsonOptions);
        var items = response.GetProperty("items");
        Assert.Equal(2, response.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, response.GetProperty("pageSize").GetInt32());
        Assert.Equal("best-match", items[0].GetProperty("listing").GetProperty("id").GetString());
        Assert.Equal(1d, items[0].GetProperty("score").GetDouble());
        Assert.Equal("second-match", items[1].GetProperty("listing").GetProperty("id").GetString());
        propertyListing.Verify(
            listing => listing.LoadAsync(cancellationSource.Token),
            Times.Once);
    }

    [Fact]
    public async Task GetListings_ReturnsRequestedPage()
    {
        var listings = Enumerable.Range(1, 4)
            .Select(index => CreateListing(
                id: $"listing-{index}",
                city: "Example City",
                price: 300_000m,
                bedrooms: 3,
                listedDate: DateOnly.FromDateTime(DateTime.UtcNow),
                description: "A test home"))
            .ToArray();
        var controller = CreateController(CreatePropertyListingMock(listings).Object);

        var result = await controller.GetListings(CancellationToken.None, page: 2);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = JsonSerializer.SerializeToElement(okResult.Value, JsonOptions);
        var items = response.GetProperty("items");
        Assert.Equal(2, response.GetProperty("page").GetInt32());
        Assert.Equal(4, response.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, response.GetProperty("totalPages").GetInt32());
        Assert.Single(items.EnumerateArray());
        Assert.Equal("listing-4", items[0].GetProperty("listing").GetProperty("id").GetString());
    }

    [Fact]
    public async Task GetListingById_ReturnsMatchingListingIgnoringIdCase()
    {
        var expectedListing = CreateListing(
            id: "Listing-123",
            city: "Example City",
            price: 300_000m,
            bedrooms: 3,
            listedDate: DateOnly.FromDateTime(DateTime.UtcNow),
            description: "A test home");
        var propertyListing = CreatePropertyListingMock([expectedListing]);
        var controller = CreateController(propertyListing.Object);

        var result = await controller.GetListingById("listing-123", CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Same(expectedListing, okResult.Value);
        propertyListing.Verify(
            listing => listing.LoadAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetListingById_ReturnsNotFound_WhenIdDoesNotExist()
    {
        var propertyListing = CreatePropertyListingMock([]);
        var controller = CreateController(propertyListing.Object);

        var result = await controller.GetListingById("missing", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        propertyListing.Verify(
            listing => listing.LoadAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(1, -1)]
    public async Task GetListings_ReturnsBadRequestForInvalidArguments_WithoutLoadingListings(
        int page,
        int? minBedrooms)
    {
        var propertyListing = CreatePropertyListingMock([]);
        var controller = CreateController(propertyListing.Object);

        var result = await controller.GetListings(
            CancellationToken.None,
            page,
            minBedrooms: minBedrooms);

        Assert.IsType<BadRequestObjectResult>(result);
        propertyListing.Verify(
            listing => listing.LoadAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetListings_ReturnsBadRequestWhenMinimumPriceExceedsMaximum_WithoutLoadingListings()
    {
        var propertyListing = CreatePropertyListingMock([]);
        var controller = CreateController(propertyListing.Object);

        var result = await controller.GetListings(
            CancellationToken.None,
            minPrice: 400_000m,
            maxPrice: 300_000m);

        Assert.IsType<BadRequestObjectResult>(result);
        propertyListing.Verify(
            listing => listing.LoadAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetListings_ReturnsBadRequestForNonpositiveBudget()
    {
        var propertyListing = CreatePropertyListingMock([]);
        var controller = CreateController(propertyListing.Object);

        var result = await controller.GetListings(
            CancellationToken.None,
            targetBudget: 0);

        Assert.IsType<BadRequestObjectResult>(result);
        propertyListing.Verify(
            listing => listing.LoadAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static ListingsController CreateController(IPropertyListing propertyListing) =>
        new(propertyListing, new ListingRelevanceScorer());

    private static Mock<IPropertyListing> CreatePropertyListingMock(IReadOnlyList<Listing> listings)
    {
        var propertyListing = new Mock<IPropertyListing>();
        propertyListing
            .Setup(listing => listing.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(listings);

        return propertyListing;
    }

    private static Listing CreateListing(
        string id,
        string city,
        decimal price,
        int bedrooms,
        DateOnly listedDate,
        string description) =>
        new()
        {
            Id = id,
            Source = "test",
            Address = "1 Main Street",
            City = city,
            State = "CA",
            Zip = "90000",
            Price = price,
            Bedrooms = bedrooms,
            Bathrooms = 2,
            Sqft = 1500,
            Latitude = 34.05,
            Longitude = -118.25,
            ListedDate = listedDate,
            Status = "active",
            Description = description
        };
}
