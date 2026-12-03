using VideoGameLibrary.Shared;

namespace VideoGameLibrary.Web.Services;

// Holds the browse grid's state (search, sort, filters, page, page size) for the
// lifetime of the user's circuit, so leaving for a game's details page and coming
// back restores exactly what they had instead of resetting to defaults.
public class BrowseState
{
    public GameQueryParameters Query { get; private set; } = NewQuery();

    // Which genre/platform deep link (?genreId= / ?platformId=) the current Query
    // was built from. Lets returning to that same URL (browser Back) restore the
    // state instead of wiping it, while a fresh badge click still starts clean.
    public string? AppliedLink { get; set; }

    public void Reset()
    {
        Query = NewQuery();
        AppliedLink = null;
    }

    private static GameQueryParameters NewQuery() =>
        new() { PageSize = 10, SortBy = "date", SortDescending = true };
}
