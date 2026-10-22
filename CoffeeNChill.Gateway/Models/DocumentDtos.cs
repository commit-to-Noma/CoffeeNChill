using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.Models;

/// <summary>Multipart form for uploading a staff document.</summary>
public class UploadDocumentForm
{
    /// <summary>The file to upload.</summary>
    [Required]
    public IFormFile File { get; set; } = null!;

    /// <summary>Folder the document is filed under, e.g. "policies".</summary>
    /// <example>policies</example>
    [Required, StringLength(100)]
    public string DirectoryName { get; set; } = string.Empty;
}

/// <summary>Metadata for a stored staff document.</summary>
public class StaffDocumentDto
{
    public string FileName { get; set; } = string.Empty;
    public string DirectoryName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long Size { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public DateTimeOffset UploadedOn { get; set; }
}
