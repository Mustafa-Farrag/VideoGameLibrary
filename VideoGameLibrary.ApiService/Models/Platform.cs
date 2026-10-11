using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity representing a gaming hardware platform (e.g., PC, PlayStation 5, Xbox Series X).
/// </summary>
/// <remarks>
/// Platform records are synchronized from the external IGDB database.
/// The primary key is the IGDB ID, rather than an auto-incrementing database number.
/// </remarks>
public class Platform
{
    /// <summary>
    /// The unique platform identifier assigned by IGDB.
    /// Marked as DatabaseGeneratedOption.None so EF Core does not try to generate it automatically.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    /// <summary>
    /// The display name of the gaming platform (e.g., "Nintendo Switch", "PC (Microsoft Windows)").
    /// </summary>
    public required string Name { get; set; }
}
