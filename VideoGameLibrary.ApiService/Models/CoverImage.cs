using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

// Local byte-cache of IGDB cover art, keyed by IGDB's own image_id.
// Populated lazily on first request - a given image_id's art never changes,
// so there's no TTL/eviction here, just insert-once-and-serve-forever.
public class CoverImage
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required string ImageId { get; set; }

    public required byte[] Data { get; set; }

    public required string ContentType { get; set; }
}
