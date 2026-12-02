using Microsoft.AspNetCore.Mvc;

namespace ZipListing.Controllers;

[ApiController]
[Route("listings")]
public sealed class ListingsController : ControllerBase
{
    private readonly IPropertyListing _loader;
    private readonly ListingRelevanceScorer _relevanceScorer;

    public ListingsController(IPropertyListing loader, ListingRelevanceScorer relevanceScorer)
    {
        _loader = loader;
        _relevanceScorer = relevanceScorer;
    }

    [HttpGet(Name = "GetListings")]
    public async Task<IActionResult> GetListings(
        CancellationToken cancellationToken,
        int page = 1,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int? minBedrooms = null,
        string? city = null,
        string? keyword = null,
        decimal? targetBudget = null)
    {
        if (page < 1)
        {
            return BadRequest("Page must be greater than or equal to 1.");
        }

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            return BadRequest("minPrice cannot be greater than maxPrice.");
        }

        if (minBedrooms.HasValue && minBedrooms < 0)
        {
            return BadRequest("minBedrooms must be greater than or equal to 0.");
        }

        if (targetBudget.HasValue && targetBudget <= 0)
        {
            return BadRequest("targetBudget must be greater than 0.");
        }

        const int pageSize = 3;
        var listings = await _loader.LoadAsync(cancellationToken);
        var filteredListings = listings.AsEnumerable();

        if (minPrice.HasValue)
        {
            filteredListings = filteredListings.Where(x => x.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            filteredListings = filteredListings.Where(x => x.Price <= maxPrice.Value);
        }

        if (minBedrooms.HasValue)
        {
            filteredListings = filteredListings.Where(x => x.Bedrooms >= minBedrooms.Value);
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            filteredListings = filteredListings.Where(x => string.Equals(x.City, city, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            filteredListings = filteredListings.Where(x =>
                !string.IsNullOrWhiteSpace(x.Description)
                && x.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        var filteredArray = filteredListings.ToArray();
        var referenceDate = DateOnly.FromDateTime(DateTime.UtcNow);

        if (targetBudget.HasValue)
        {
            filteredArray = filteredArray
                .OrderByDescending(x => _relevanceScorer.CalculateScore(x, targetBudget.Value, referenceDate))
                .ToArray();
        }

        var totalCount = filteredArray.Length;
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = filteredArray
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                listing = x,
                score = targetBudget.HasValue
                    ? _relevanceScorer.CalculateScore(x, targetBudget.Value, referenceDate)
                    : (double?)null
            })
            .ToArray();

        return Ok(new
        {
            page,
            pageSize,
            targetBudget,
            totalCount,
            totalPages,
            items
        });
    }

    [HttpGet("{id}", Name = "GetListingById")]
    public async Task<IActionResult> GetListingById(string id, CancellationToken cancellationToken)
    {
        var listings = await _loader.LoadAsync(cancellationToken);
        var listing = listings.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));

        return listing is null ? NotFound() : Ok(listing);
    }
}
