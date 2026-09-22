using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Data;

public class Genre
{
    // This is IGDB's own id, supplied by the app - not a SQL Server IDENTITY column.
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    public required string Name { get; set; }
}
