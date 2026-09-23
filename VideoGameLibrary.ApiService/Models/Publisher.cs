using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

public class Publisher
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public long IgdbId { get; set; }

    public required string Name { get; set; }
}
