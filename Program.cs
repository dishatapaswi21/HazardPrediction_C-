using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using WeatherHazardApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register Services
builder.Services.AddHttpClient<IWeatherService, WeatherService>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IHazardService, HazardService>();

// Notification Services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ILocalWeatherService, LocalWeatherService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddControllersWithViews();

// Add Azure Blob Storage
builder.Services.AddSingleton(x =>
{
    var connectionString = builder.Configuration["AzureStorage:ConnectionString"];
    var containerName = builder.Configuration["AzureStorage:ContainerName"];
    var blobServiceClient = new BlobServiceClient(connectionString);
    var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

    // Ensure container exists (sync wait during startup)
    containerClient.CreateIfNotExistsAsync().GetAwaiter().GetResult();

    return containerClient;
});

// Add Cosmos DB and ensure DB + container exist
builder.Services.AddSingleton(x =>
{
    var connectionString = builder.Configuration["CosmosDb:https://db2711.documents.azure.com:443/;AccountKey=TDjVkmAF4uEzOFBTRNR1jBqp9XIIZ7YJRP5ZZ0SB8bnGhUrsOEBbspz6vd42rW3to01kKsKwrCmJACDbSbtneg==;"];
    var databaseName = builder.Configuration["CosmosDb:WaetherData"];
    var containerName = builder.Configuration["CosmosDb:ContainerName"];
    
    var cosmosClient = new CosmosClient(connectionString);

    // Ensure database and container exist (sync wait during startup)
    cosmosClient.CreateDatabaseIfNotExistsAsync(databaseName).GetAwaiter().GetResult();
    // choose a partition key path that matches your model (e.g. "/City")
    cosmosClient.GetDatabase(databaseName)
                .CreateContainerIfNotExistsAsync(containerName, "/City")
                .GetAwaiter().GetResult();

    return cosmosClient.GetDatabase(databaseName).GetContainer(containerName);
});

var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();

app.UseAuthorization();

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=UserCoverage}/{action=Index}/{id?}");

app.Run();
