using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity representing a game category or genre (e.g., Action, RPG, Shooter).
/// </summary>
/// <remarks>
/// Genres are synchronized from the external IGDB database.
/// The primary key is the IGDB ID, rather than an auto-incrementing database number.
/// </remarks>
public class Genre
{
    /// <summary>
    /// The unique genre identifier assigned by IGDB.
    /// Marked as DatabaseGeneratedOption.None so EF Core does not try to generate it automatically.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    /// <summary>
    /// The display name of the genre (e.g., "Role-playing (RPG)").
    /// </summary>
    public required string Name { get; set; }
}
