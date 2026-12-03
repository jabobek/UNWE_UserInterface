using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using ModelStorageService.Controllers;
using ModelStorageService.Data;
using ModelStorageService.Models;

namespace ModelStorageService.Tests;

public class ModelsControllerTests : IDisposable
{
    private readonly string _tempDir;

    public ModelsControllerTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"bom-model-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private ModelsController CreateController(FakeModelRepository repo, int userId, long maxFileSizeBytes = 104_857_600)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ModelStorage:BasePath"] = _tempDir,
                ["ModelStorage:MaxFileSizeBytes"] = maxFileSizeBytes.ToString()
            })
            .Build();

        var controller = new ModelsController(repo, config)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim("sub", userId.ToString()),
                        new Claim("role", "User")
                    ], "TestAuth"))
                }
            }
        };

        return controller;
    }

    private static IFormFile CreateFormFile(string fileName, string content)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    private const string ValidAsciiCube = """
        solid cube
          facet normal 0 0 0
            outer loop
              vertex 0 0 0
              vertex 10 0 0
              vertex 10 10 0
            endloop
          endfacet
          facet normal 0 0 0
            outer loop
              vertex 0 0 0
              vertex 10 10 0
              vertex 0 10 0
            endloop
          endfacet
          facet normal 0 0 0
            outer loop
              vertex 0 0 10
              vertex 10 10 10
              vertex 10 0 10
            endloop
          endfacet
          facet normal 0 0 0
            outer loop
              vertex 0 0 10
              vertex 0 10 10
              vertex 10 10 10
            endloop
          endfacet
        endsolid cube
        """;

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("notes.txt")]
    [InlineData("model.glb")]
    public async Task Upload_DisallowedExtension_ReturnsBadRequest(string fileName)
    {
        var repo = new FakeModelRepository();
        var controller = CreateController(repo, userId: 1);
        var file = CreateFormFile(fileName, ValidAsciiCube);

        var result = await controller.Upload(file, "Bad Format", null, null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, badRequest.StatusCode);
    }

    [Fact]
    public async Task Upload_ExceedingOneGigabyteQuota_ReturnsPayloadTooLarge()
    {
        const long oneGigabyte = 1_073_741_824L;
        var file = CreateFormFile("part.stl", ValidAsciiCube);
        var repo = new FakeModelRepository
        {
            Quota = new QuotaStatusDto
            {
                QuotaBytes = oneGigabyte,
                UsedBytes = oneGigabyte - file.Length + 1,
                RemainingBytes = file.Length - 1,
                OwnedModelCount = 3
            }
        };

        var controller = CreateController(repo, userId: 1);
        var result = await controller.Upload(file, "Over Quota Model", null, null);

        var statusResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, statusResult.StatusCode);
        Assert.Empty(Directory.GetFiles(_tempDir, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Upload_WithinQuota_SavesFileAndReturnsCreatedModel()
    {
        var repo = new FakeModelRepository();
        var controller = CreateController(repo, userId: 1);
        var file = CreateFormFile("part.stl", ValidAsciiCube);

        var result = await controller.Upload(file, "Valid Part", "Test", "Brackets", "mm", isPublic: true);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var dto = Assert.IsType<Model3dDto>(created.Value);
        Assert.Equal("Valid Part", dto.Name);
        Assert.Equal("STL", dto.FileFormat);
        Assert.Single(Directory.GetFiles(_tempDir, "*.stl", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task Download_PublicModelByNonOwner_ReturnsForbid()
    {
        string relativePath = "1/test-model.stl";
        string fullPath = Path.Combine(_tempDir, "1", "test-model.stl");
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, ValidAsciiCube);

        var repo = new FakeModelRepository
        {
            StorageRecord = new ModelStorageRecord
            {
                ModelId = 42,
                OwnerUserId = 1,
                Name = "Shared Bracket",
                FileFormat = "STL",
                StoragePath = relativePath,
                IsPublic = true
            }
        };

        var nonOwnerController = CreateController(repo, userId: 2);
        var result = await nonOwnerController.Download(42);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Download_OwnedModel_ReturnsPhysicalFile()
    {
        string relativePath = "1/owned-model.stl";
        string fullPath = Path.Combine(_tempDir, "1", "owned-model.stl");
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, ValidAsciiCube);

        var repo = new FakeModelRepository
        {
            StorageRecord = new ModelStorageRecord
            {
                ModelId = 42,
                OwnerUserId = 1,
                Name = "Owned Bracket",
                FileFormat = "STL",
                StoragePath = relativePath,
                IsPublic = false
            }
        };

        var ownerController = CreateController(repo, userId: 1);
        var result = await ownerController.Download(42);

        var fileResult = Assert.IsType<PhysicalFileResult>(result);
        Assert.Equal("Owned Bracket.stl", fileResult.FileDownloadName);
    }

    [Fact]
    public async Task GetModel_PrivateModelByNonOwner_ReturnsForbid()
    {
        var repo = new FakeModelRepository
        {
            ModelDto = new Model3dDto
            {
                ModelId = 10,
                OwnerUserId = 1,
                Name = "Private Part",
                IsPublic = false,
                IsOwner = false
            }
        };

        var nonOwnerController = CreateController(repo, userId: 2);
        var result = await nonOwnerController.GetModel(10);

        Assert.IsType<ForbidResult>(result.Result);
    }

    private sealed class FakeModelRepository : IModelRepository
    {
        public QuotaStatusDto Quota { get; set; } = new()
        {
            QuotaBytes = 1_073_741_824L,
            UsedBytes = 0,
            RemainingBytes = 1_073_741_824L,
            OwnedModelCount = 0
        };

        public ModelStorageRecord? StorageRecord { get; set; }
        public Model3dDto? ModelDto { get; set; }

        public Task<QuotaStatusDto> GetQuotaAsync(int userId) => Task.FromResult(Quota);

        public Task<IReadOnlyList<Model3dDto>> GetPublicLibraryAsync(int currentUserId, string? search, string? format, string? category)
            => Task.FromResult<IReadOnlyList<Model3dDto>>([]);

        public Task<IReadOnlyList<Model3dDto>> GetMyModelsAsync(int currentUserId)
            => Task.FromResult<IReadOnlyList<Model3dDto>>([]);

        public Task<Model3dDto?> GetModelByIdAsync(int modelId, int currentUserId)
            => Task.FromResult(ModelDto);

        public Task<ModelStorageRecord?> GetStorageRecordAsync(int modelId)
            => Task.FromResult(StorageRecord);

        public Task<int> InsertModelAsync(
            int ownerUserId,
            string name,
            string? description,
            string? category,
            string fileFormat,
            string storagePath,
            long fileSizeBytes,
            GeometryMetrics metrics,
            bool isPublic,
            decimal? defaultMaterialId)
        {
            ModelDto = new Model3dDto
            {
                ModelId = 1,
                OwnerUserId = ownerUserId,
                Name = name,
                Description = description,
                Category = category,
                FileFormat = fileFormat,
                FileSizeBytes = fileSizeBytes,
                VolumeCm3 = metrics.VolumeCm3,
                SurfaceAreaCm2 = metrics.SurfaceAreaCm2,
                DimXMm = metrics.DimXMm,
                DimYMm = metrics.DimYMm,
                DimZMm = metrics.DimZMm,
                TriangleCount = metrics.TriangleCount,
                IsPublic = isPublic,
                IsOwner = true
            };
            return Task.FromResult(1);
        }

        public Task<bool> UpdateModelAsync(int modelId, int ownerUserId, UpdateModelRequest request) => Task.FromResult(true);
        public Task<bool> DeleteModelAsync(int modelId, int ownerUserId) => Task.FromResult(true);
        public Task AddToMyListAsync(int userId, int modelId, string? customNote) => Task.CompletedTask;
        public Task<bool> RemoveFromMyListAsync(int userId, int modelId) => Task.FromResult(true);
    }
}
