using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity representing a game publishing company (e.g., Nintendo, Electronic Arts, Sony Interactive Entertainment).
/// </summary>
public class Publisher
{
    /// <summary>
    /// The company ID assigned by IGDB.
    /// Marked as DatabaseGeneratedOption.None so EF Core does not generate it automatically.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    /// <summary>
    /// The public trade name of the publisher.
    /// </summary>
    public required string Name { get; set; }
}
