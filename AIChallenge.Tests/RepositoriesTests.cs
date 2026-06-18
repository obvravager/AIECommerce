using System.Text.Json;
using AIChallenge.Models;
using AIChallenge.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace AIChallenge.Tests;

public sealed class RepositoriesTests
{
    [Fact]
    public async Task ReadAsync_CreatesSeedFile_WhenDataFileDoesNotExist()
    {
        string rootPath = CreateTempDirectory();
        try
        {
            JsonEcommerceRepository repository = CreateRepository(rootPath);

            AppData data = await repository.ReadAsync();

            string filePath = Path.Combine(rootPath, "DataStore", "ecommerce.json");
            Assert.True(File.Exists(filePath));
            Assert.NotEmpty(data.Products);
            Assert.NotEmpty(data.AddressCatalog);
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task ReadAsync_CompletesMissingCollections_AndPersistsChanges()
    {
        string rootPath = CreateTempDirectory();
        try
        {
            string dataDirectory = Path.Combine(rootPath, "DataStore");
            Directory.CreateDirectory(dataDirectory);
            string filePath = Path.Combine(dataDirectory, "ecommerce.json");
            await File.WriteAllTextAsync(filePath, "{}");

            JsonEcommerceRepository repository = CreateRepository(rootPath);

            AppData data = await repository.ReadAsync();
            string persistedJson = await File.ReadAllTextAsync(filePath);
            AppData persisted = JsonSerializer.Deserialize<AppData>(persistedJson, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

            Assert.NotEmpty(data.Products);
            Assert.NotEmpty(data.AddressCatalog);
            Assert.NotEmpty(persisted.Products);
            Assert.NotEmpty(persisted.AddressCatalog);
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task ReadAsync_UsesSeedData_WhenJsonIsNull()
    {
        string rootPath = CreateTempDirectory();
        try
        {
            string dataDirectory = Path.Combine(rootPath, "DataStore");
            Directory.CreateDirectory(dataDirectory);
            string filePath = Path.Combine(dataDirectory, "ecommerce.json");
            await File.WriteAllTextAsync(filePath, "null");

            JsonEcommerceRepository repository = CreateRepository(rootPath);

            AppData data = await repository.ReadAsync();

            Assert.NotEmpty(data.Products);
            Assert.NotEmpty(data.AddressCatalog);
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Fact]
    public async Task WriteAsync_WritesProvidedData_WhenDataFileAlreadyExists()
    {
        string rootPath = CreateTempDirectory();
        try
        {
            JsonEcommerceRepository repository = CreateRepository(rootPath);
            await repository.ReadAsync();

            AppData dataToPersist = new()
            {
                Customers =
                [
                    new Customer(
                        "CUS-001",
                        "Cliente Prueba",
                        "GODE561231HDFBCD05",
                        new DateOnly(1990, 1, 1),
                        new Address("Calle 1", "Colima Centro", "28000", "Colima", "Colima"),
                        new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))
                ]
            };

            await repository.WriteAsync(dataToPersist);
            AppData persisted = await repository.ReadAsync();

            Assert.Single(persisted.Customers);
            Assert.Equal("CUS-001", persisted.Customers[0].Id);
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    private static JsonEcommerceRepository CreateRepository(string rootPath)
    {
        TestWebHostEnvironment environment = new()
        {
            ContentRootPath = rootPath,
            ContentRootFileProvider = new NullFileProvider(),
            WebRootPath = rootPath,
            WebRootFileProvider = new NullFileProvider(),
            EnvironmentName = "Development",
            ApplicationName = "AIChallenge.Tests"
        };

        return new JsonEcommerceRepository(environment);
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), $"aichallenge-repo-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = string.Empty;

        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();

        public string WebRootPath { get; set; } = string.Empty;

        public string EnvironmentName { get; set; } = string.Empty;

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
