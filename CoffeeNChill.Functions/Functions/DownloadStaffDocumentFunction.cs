using System.Net;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions
{
    public class DownloadStaffDocumentFunction
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<DownloadStaffDocumentFunction> _logger;

        public DownloadStaffDocumentFunction(
            IFileStorageService fileStorageService,
            ILogger<DownloadStaffDocumentFunction> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        [Function("DownloadDocument")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(
                AuthorizationLevel.Function,
                "get",
                Route = "documents/{directory}/{fileName}")]
            HttpRequestData req,
            string directory,
            string fileName)
        {
            try
            {
                var fileStream = await _fileStorageService.DownloadDocumentAsync(fileName, directory);

                if (fileStream == null)
                {
                    var notFound = req.CreateResponse(HttpStatusCode.NotFound);
                    await notFound.WriteAsJsonAsync(new
                    {
                        message = $"Document '{fileName}' not found in directory '{directory}'."
                    });
                    return notFound;
                }

                var response = req.CreateResponse(HttpStatusCode.OK);
                response.Headers.Add("Content-Type", "application/octet-stream");
                response.Headers.Add("Content-Disposition", $"attachment; filename=\"{fileName}\"");

                await fileStream.CopyToAsync(response.Body);
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading document '{FileName}' from directory '{Directory}'.", fileName, directory);

                var response = req.CreateResponse(HttpStatusCode.InternalServerError);
                await response.WriteAsJsonAsync(new
                {
                    message = "Error downloading document.",
                    error = ex.Message
                });

                return response;
            }
        }
    }
}