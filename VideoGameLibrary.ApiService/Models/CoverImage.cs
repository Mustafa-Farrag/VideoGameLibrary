using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VideoGameLibrary.ApiService.Models;

/// <summary>
/// Database entity that caches raw cover image binaries downloaded from the IGDB CDN.
/// </summary>
/// <remarks>
/// Caching images in the local database avoids repeated external network requests
/// to IGDB when users repeatedly browse games and view covers.
/// </remarks>
public class CoverImage
{
    /// <summary>
    /// The alphanumeric image ID string assigned by IGDB (e.g., "co1r0o").
    /// Acts as the primary key.
    /// </summary>
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public required string ImageId { get; set; }

    /// <summary>
    /// The raw binary bytes of the image file (such as a JPEG file).
    /// </summary>
    public required byte[] Data { get; set; }

    /// <summary>
    /// The MIME content-type of the image (e.g., "image/jpeg"), used in the HTTP Content-Type header when serving the file.
    /// </summary>
    public required string ContentType { get; set; }
}
