using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity representing a game development company or studio (e.g., FromSoftware, Valve, Naughty Dog).
/// </summary>
public class Developer
{
    /// <summary>
    /// The company ID assigned by IGDB.
    /// Marked as DatabaseGeneratedOption.None so EF Core does not generate it automatically.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    /// <summary>
    /// The name of the game developer studio.
    /// </summary>
    public required string Name { get; set; }
}
