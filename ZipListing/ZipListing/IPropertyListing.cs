namespace ZipListing;

public interface IPropertyListing
{
    Task<IReadOnlyList<Listing>> LoadAsync(CancellationToken cancellationToken = default);
}
