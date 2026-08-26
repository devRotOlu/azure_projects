using System.Text;
using System.Text.Json;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;

namespace File_Upload_API.Services
{
    public class QueueStorageService
    {
        private readonly QueueClient _queueClient;

        public QueueStorageService(IConfiguration configuration)
        {
            var connectionString =
                configuration["AzureQueueStorage:ConnectionString"]
                ?? throw new InvalidOperationException(
                    "Azure Queue Storage connection string is not configured.");

            var queueName =
                configuration["AzureQueueStorage:QueueName"]
                ?? throw new InvalidOperationException(
                    "Azure Queue Storage name is not configured.");

            _queueClient = new QueueClient(
                connectionString,
                queueName);
        }

        public async Task SendMessageAsync(
            object message,
            CancellationToken cancellationToken = default)
        {
            await _queueClient.CreateIfNotExistsAsync(
                cancellationToken: cancellationToken);

            var json = JsonSerializer.Serialize(message);

            await _queueClient.SendMessageAsync(
                Convert.ToBase64String(Encoding.UTF8.GetBytes(json)),
                cancellationToken: cancellationToken);
        }
    }
}