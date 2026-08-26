using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

namespace File_Upload_API.Services
{
    public class BlobStorageService
    {
        private readonly BlobContainerClient _containerClient;
        private readonly StorageSharedKeyCredential _storageCredential;

        public BlobStorageService(IConfiguration configuration)
        {
            var connectionString =
                configuration["AzureBlobStorage:ConnectionString"]
                ?? throw new InvalidOperationException(
                    "Azure Blob Storage connection string is not configured.");

            var containerName =
                configuration["AzureBlobStorage:ContainerName"]
                ?? throw new InvalidOperationException(
                    "Azure Blob Storage container name is not configured.");

            var blobServiceClient = new BlobServiceClient(connectionString);

            _containerClient =
                blobServiceClient.GetBlobContainerClient(containerName);

            // Extract account name and account key from the connection string
            var connectionStringParts = connectionString
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Split('=', 2))
                .ToDictionary(
                    part => part[0],
                    part => part.Length > 1 ? part[1] : string.Empty);

            var accountName = connectionStringParts["AccountName"];
            var accountKey = connectionStringParts["AccountKey"];

            _storageCredential =
                new StorageSharedKeyCredential(accountName, accountKey);
        }

        public async Task<string> UploadAsync(
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            await _containerClient.CreateIfNotExistsAsync(
                cancellationToken: cancellationToken);

            var blobName =
                $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";

            var blobClient =
                _containerClient.GetBlobClient(blobName);

            await using var stream = file.OpenReadStream();

            var options = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = file.ContentType
                }
            };

            await blobClient.UploadAsync(
                stream,
                options,
                cancellationToken);

            return GenerateReadOnlySasUrl(blobClient);
        }

        private string GenerateReadOnlySasUrl(BlobClient blobClient)
        {
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerClient.Name,
                BlobName = blobClient.Name,
                Resource = "b",
                ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(10)
            };

            sasBuilder.SetPermissions(
                BlobSasPermissions.Read);

            return blobClient
                .GenerateSasUri(sasBuilder)
                .ToString();
        }
    }
}