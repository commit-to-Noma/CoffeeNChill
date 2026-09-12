using CoffeeNChill.Functions.Properties.Models;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoffeeNChill.Functions.Properties.Interfaces
{
    public class DownloadedDocument
    {
        public Stream Stream { get; set; } = null!;
        public string ContentType { get; set; } = "application/octet-stream";
    }

    public interface IFileStorageService
    {
        Task<StaffDocument> UploadDocumentAsync(IFormFile file, string directoryName);

        Task<DownloadedDocument?> DownloadDocumentAsync(string fileName);

        Task<bool> DeleteDocumentAsync(string fileName);

        Task<List<StaffDocument>> GetaLLDocumentsAsync();
    }
}