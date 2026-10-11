namespace VideoGameLibrary.Shared;

/// <summary>
/// Represents a basic key-value lookup item (such as a Genre or Gaming Platform).
/// </summary>
/// <remarks>
/// This lightweight object transfers identifier and human-readable name pairs
/// between the backend database, external IGDB services, and the web user interface.
/// </remarks>
/// <param name="Id">The unique identifier from the database or external service (IGDB).</param>
/// <param name="Name">The display name of the item (e.g., "Role-playing (RPG)", "PlayStation 5").</param>
public record LookupItemDto(long Id, string Name);
