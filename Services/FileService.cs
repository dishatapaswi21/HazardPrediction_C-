using System.Text.Json;
using Azure.Storage.Blobs;
using Azure.Cosmos;
using WeatherHazardApi.Models;

namespace WeatherHazardApi.Services
{
    public class FileService : IFileService
    {
        private readonly BlobContainerClient _blobContainerClient;
        private readonly Container _cosmosContainer;
        private readonly ILogger<FileService> _logger;

        public FileService(BlobContainerClient blobContainerClient, Container cosmosContainer, ILogger<FileService> logger)
        {
            _blobContainerClient = blobContainerClient;
            _cosmosContainer = cosmosContainer;
            _logger = logger;
        }

        public async Task SaveWeatherAsync(UnifiedWeatherResponse weatherData)
        {
            try
            {
                // Sanitize city name
                var safeCityName = string.Join("", weatherData.City.Split(Path.GetInvalidFileNameChars()));
                var date = DateTime.Now.ToString("yyyy-MM-dd");
                var fileName = $"{safeCityName}_{date}.json";

                // Serialize data
                var json = JsonSerializer.Serialize(weatherData, new JsonSerializerOptions { WriteIndented = true });
                var bytes = System.Text.Encoding.UTF8.GetBytes(json);

                // Upload to Blob Storage
                BlobClient blobClient = _blobContainerClient.GetBlobClient(fileName);
                await blobClient.UploadAsync(new BinaryData(bytes), overwrite: true);
                
                var blobUri = blobClient.Uri.ToString();
                _logger.LogInformation("Uploaded weather data to Blob: {BlobUri}", blobUri);

                // Store metadata in Cosmos DB
                var cosmosDocument = new
                {
                    id = Guid.NewGuid().ToString(),
                    City = weatherData.City,
                    Date = date,
                    BlobPath = blobUri,
                    FileName = fileName,
                    CreatedAt = DateTime.UtcNow
                };

                await _cosmosContainer.CreateItemAsync(cosmosDocument);
                _logger.LogInformation("Saved weather blob reference to Cosmos DB for {City}", weatherData.City);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving weather data for {City}", weatherData.City);
            }
        }
    }
}