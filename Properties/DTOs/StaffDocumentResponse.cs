using System;

namespace CoffeeNChill.Functions.Properties.DTOs
{
    public class StaffDocumentResponse
    {
        public string FileName { get; set; } = string.Empty;
        public string DirectoryName { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public long Size { get; set; }
        public string ContentType { get; set; } = string.Empty;
        public DateTimeOffset UploadedOn { get; set; }
    }
}