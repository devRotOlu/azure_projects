using System.IO;
using Azure.Data.Tables;
using Azure_Functions.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Azure_Functions;

// public class DocumentUploadedFunction(
//     ILogger<DocumentUploadedFunction> logger)
// {
//     private readonly ILogger<DocumentUploadedFunction> _logger = logger;

//     [Function(nameof(DocumentUploadedFunction))]
//     public async Task Run(
//         [BlobTrigger(
//             "documents/{name}",
//             Connection = "AzureBlobStorage")]
//         Stream stream,
//         string name)
//     {
//         _logger.LogInformation(
//             "Blob received: {Name}, Size: {Size} bytes",
//             name,
//             stream.Length);

//         var connectionString =
//             Environment.GetEnvironmentVariable("AzureTableStorage");

//         var tableClient = new TableClient(
//             connectionString,
//             "Documents");

//         await tableClient.CreateIfNotExistsAsync();

//         var document = new DocumentEntity
//         {
//             PartitionKey = "documents",
//             RowKey = Guid.NewGuid().ToString(),

//             FileName = name,
//             BlobName = name,
//             Size = stream.Length,
//             ContentType = "application/octet-stream",
//             UploadedAt = DateTimeOffset.UtcNow
//         };

//         await tableClient.AddEntityAsync(document);

//         _logger.LogInformation(
//             "Document metadata saved to Table Storage. RowKey: {RowKey}",
//             document.RowKey);
//     }
// }



public class DocumentUploadedFunction(
    ILogger<DocumentUploadedFunction> logger)
{
    private readonly ILogger<DocumentUploadedFunction> _logger = logger;

    [Function(nameof(DocumentUploadedFunction))]
    public async Task Run(
        [QueueTrigger(
            "document-processing",
            Connection = "AzureQueueStorage")]
        string message)
    {
        _logger.LogInformation(
            "Queue message received: {Message}",
            message);

        var connectionString =
            Environment.GetEnvironmentVariable("AzureTableStorage");

        var tableClient = new TableClient(
            connectionString,
            "Documents");

        await tableClient.CreateIfNotExistsAsync();

        var document = new DocumentEntity
        {
            PartitionKey = "documents",
            RowKey = Guid.NewGuid().ToString(),

            FileName = message,
            BlobName = message,
            Size = 0,
            ContentType = "application/octet-stream",
            UploadedAt = DateTimeOffset.UtcNow
        };

        await tableClient.AddEntityAsync(document);

        _logger.LogInformation(
            "Document metadata saved to Table Storage. RowKey: {RowKey}",
            document.RowKey);
    }
}