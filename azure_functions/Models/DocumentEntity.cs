using Azure;
using Azure.Data.Tables;

namespace Azure_Functions.Models;
public class DocumentEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "documents";

    public string RowKey { get; set; } = Guid.NewGuid().ToString();

    public string FileName { get; set; } = string.Empty;

    public string BlobName { get; set; } = string.Empty;

    public long Size { get; set; }

    public string ContentType { get; set; } = string.Empty;

    public DateTimeOffset UploadedAt { get; set; }

    public ETag ETag { get; set; }

    public DateTimeOffset? Timestamp { get; set; }
}