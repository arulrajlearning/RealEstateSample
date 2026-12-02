using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace ZipListing.Tests;

public sealed class PropertyListingTests : IDisposable
{
    private readonly string _contentRootPath = Path.Combine(
        Path.GetTempPath(),
        $"ZipListing.Tests.{Guid.NewGuid():N}");

    [Fact]
    public async Task LoadAsync_DeserializesListingsFromContentRoot()
    {
        Directory.CreateDirectory(_contentRootPath);
        await File.WriteAllTextAsync(
            Path.Combine(_contentRootPath, "sample_listings.json"),
            """
            [
              {
                "id": "listing-1",
                "source": "test",
                "address": "1 Main Street",
                "city": "Example City",
                "state": "CA",
                "zip": "90000",
                "price": 325000,
                "bedrooms": 3,
                "bathrooms": 2,
                "sqft": 1500,
                "latitude": 34.05,
                "longitude": -118.25,
                "listedDate": "2026-11-30",
                "status": "active",
                "description": "A test listing"
              }
            ]
            """);

        IPropertyListing loader = new PropertyListing(new TestHostEnvironment(_contentRootPath));

        var listings = await loader.LoadAsync();

        var listing = Assert.Single(listings);
        Assert.Equal("listing-1", listing.Id);
        Assert.Equal("Example City", listing.City);
        Assert.Equal(325_000m, listing.Price);
        Assert.Equal(new DateOnly(2026, 11, 30), listing.ListedDate);
        Assert.Equal("A test listing", listing.Description);
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyList_WhenJsonIsNull()
    {
        Directory.CreateDirectory(_contentRootPath);
        await File.WriteAllTextAsync(
            Path.Combine(_contentRootPath, "sample_listings.json"),
            "null");

        IPropertyListing loader = new PropertyListing(new TestHostEnvironment(_contentRootPath));

        var listings = await loader.LoadAsync();

        Assert.Empty(listings);
    }

    public void Dispose()
    {
        if (Directory.Exists(_contentRootPath))
        {
            Directory.Delete(_contentRootPath, recursive: true);
        }
    }

    private sealed class TestHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";

        public string ApplicationName { get; set; } = "ZipListing.Tests";

        public string ContentRootPath { get; set; } = contentRootPath;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
