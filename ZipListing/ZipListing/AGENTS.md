# Agent guidance

## Project

- This folder contains the `ZipListing` ASP.NET Core minimal API, targeting .NET 10 with nullable reference types and implicit usings enabled.
- The solution is `..\ZipListing.slnx`. The React client is in `..\zipX`; keep backend changes scoped to this project unless the task also requires a client change.
- The API loads listing data from `sample_listings.json` through `ListingJsonLoader`. Keep the JSON shape aligned with the `Listing` model.

## Build and run

Run these commands from this folder:

```powershell
dotnet build ZipListing.csproj
dotnet run --project ZipListing.csproj
dotnet test ..\ZipListing.slnx
```

There is currently no test project in the solution. If you add tests, use the repository's existing solution and test conventions, and run the relevant tests plus the build.

## Backend conventions

- Follow the existing minimal-API style in `Program.cs`; use dependency injection for application services.
- Keep listing filtering, paging, scoring, and response behavior consistent across the `/listings` endpoints. Validate query inputs and return explicit HTTP errors for invalid values.
- Pass the request `CancellationToken` through asynchronous I/O.
- Preserve the existing case-insensitive behavior for city, keyword, and listing-ID comparisons.
- The `ZipXCors` policy currently allows the local Vite origin `http://localhost:5173`; coordinate origin changes with the frontend rather than broadening CORS unnecessarily.
- Keep OpenAPI exposure limited to development unless the deployment requirements explicitly change.
- Do not edit generated `bin/` or `obj/` files. Update `ZipListing.http` when endpoint examples or API behavior change.
