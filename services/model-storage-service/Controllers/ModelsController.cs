using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ModelStorageService.Data;
using ModelStorageService.Models;
using ModelStorageService.Services;

namespace ModelStorageService.Controllers;

[ApiController]
[Route("api/models")]
[Authorize]
public sealed class ModelsController : ControllerBase
{
    private readonly IModelRepository _repo;
    private readonly string _baseStoragePath;
    private readonly long _maxFileSizeBytes;

    public ModelsController(IModelRepository repo, IConfiguration configuration)
    {
        _repo = repo;
        _baseStoragePath = Path.GetFullPath(
            configuration["ModelStorage:BasePath"]
            ?? throw new InvalidOperationException("Missing ModelStorage:BasePath configuration."));
        _maxFileSizeBytes = long.Parse(configuration["ModelStorage:MaxFileSizeBytes"] ?? "104857600");
        Directory.CreateDirectory(_baseStoragePath);
    }

    [HttpGet("quota")]
    public async Task<ActionResult<QuotaStatusDto>> GetQuota()
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();
        return Ok(await _repo.GetQuotaAsync(userId));
    }

    [HttpGet("library")]
    public async Task<ActionResult<IEnumerable<Model3dDto>>> GetLibrary(
        [FromQuery] string? search = null,
        [FromQuery] string? format = null,
        [FromQuery] string? category = null)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();
        return Ok(await _repo.GetPublicLibraryAsync(userId, search, format, category));
    }

    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<Model3dDto>>> GetMyModels()
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();
        return Ok(await _repo.GetMyModelsAsync(userId));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Model3dDto>> GetModel(int id)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        Model3dDto? model = await _repo.GetModelByIdAsync(id, userId);
        if (model is null) return NotFound();
        if (!model.IsOwner && !model.IsPublic) return Forbid();

        return Ok(model);
    }

    [HttpPost("upload")]
    public async Task<ActionResult<Model3dDto>> Upload(
        [FromForm] IFormFile file,
        [FromForm] string name,
        [FromForm] string? description,
        [FromForm] string? category,
        [FromForm] string unit = "mm",
        [FromForm] bool isPublic = false,
        [FromForm] decimal? defaultMaterialId = null)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "A non-empty STL or OBJ file is required." });
        }

        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
        {
            return BadRequest(new { message = "Model name is required (max 150 characters)." });
        }

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        string fileFormat = ext switch
        {
            ".stl" => "STL",
            ".obj" => "OBJ",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(fileFormat))
        {
            return BadRequest(new { message = "Unsupported file format. Only .stl and .obj files are allowed." });
        }

        if (file.Length > _maxFileSizeBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new
            {
                message = $"File exceeds maximum allowed single-file limit of {_maxFileSizeBytes} bytes."
            });
        }

        // Enforce 1 GB per-user storage quota
        QuotaStatusDto quota = await _repo.GetQuotaAsync(userId);
        if (quota.UsedBytes + file.Length > quota.QuotaBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, new
            {
                message = "User storage quota exceeded.",
                usedBytes = quota.UsedBytes,
                quotaBytes = quota.QuotaBytes,
                fileSizeBytes = file.Length
            });
        }

        GeometryMetrics metrics;
        string relativePath = Path.Combine(userId.ToString(), $"{Guid.NewGuid():N}{ext}");
        string fullPath = ResolveSafePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        try
        {
            await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                await file.CopyToAsync(fs);
                fs.Position = 0;
                metrics = ModelGeometryParser.Parse(fs, fileFormat, unit);
            }
        }
        catch (InvalidDataException ex)
        {
            DeleteFileIfExists(fullPath);
            return BadRequest(new { message = ex.Message });
        }
        catch
        {
            DeleteFileIfExists(fullPath);
            throw;
        }

        try
        {
            int modelId = await _repo.InsertModelAsync(
                userId,
                name,
                description,
                category,
                fileFormat,
                relativePath.Replace('\\', '/'),
                file.Length,
                metrics,
                isPublic,
                defaultMaterialId);

            Model3dDto created = (await _repo.GetModelByIdAsync(modelId, userId))!;
            return CreatedAtAction(nameof(GetModel), new { id = modelId }, created);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            DeleteFileIfExists(fullPath);
            return BadRequest(new { message = "Referenced default material does not exist." });
        }
        catch
        {
            DeleteFileIfExists(fullPath);
            throw;
        }
    }

    [HttpGet("{id:int}/preview")]
    public async Task<IActionResult> Preview(int id)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        ModelStorageRecord? record = await _repo.GetStorageRecordAsync(id);
        if (record is null) return NotFound();
        if (record.OwnerUserId != userId && !record.IsPublic) return Forbid();

        string fullPath = ResolveSafePath(record.StoragePath);
        if (!System.IO.File.Exists(fullPath)) return NotFound();

        return PhysicalFile(fullPath, "application/octet-stream");
    }

    [HttpGet("{id:int}/download")]
    public async Task<IActionResult> Download(int id)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        ModelStorageRecord? record = await _repo.GetStorageRecordAsync(id);
        if (record is null) return NotFound();

        // Source 3D file download is strictly restricted to the model owner
        if (record.OwnerUserId != userId)
        {
            return Forbid();
        }

        string fullPath = ResolveSafePath(record.StoragePath);
        if (!System.IO.File.Exists(fullPath)) return NotFound();

        string safeDownloadName = $"{SanitizeFileName(record.Name)}.{record.FileFormat.ToLowerInvariant()}";
        return PhysicalFile(fullPath, "application/octet-stream", safeDownloadName);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Model3dDto>> Update(int id, [FromBody] UpdateModelRequest request)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        ModelStorageRecord? record = await _repo.GetStorageRecordAsync(id);
        if (record is null) return NotFound();
        if (record.OwnerUserId != userId) return Forbid();

        try
        {
            await _repo.UpdateModelAsync(id, userId, request);
            return Ok(await _repo.GetModelByIdAsync(id, userId));
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return BadRequest(new { message = "Referenced material or product does not exist." });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        ModelStorageRecord? record = await _repo.GetStorageRecordAsync(id);
        if (record is null) return NotFound();
        if (record.OwnerUserId != userId) return Forbid();

        bool deleted = await _repo.DeleteModelAsync(id, userId);
        if (!deleted) return NotFound();

        DeleteFileIfExists(ResolveSafePath(record.StoragePath));
        return NoContent();
    }

    [HttpPost("{id:int}/my-list")]
    public async Task<IActionResult> AddToMyList(int id, [FromBody] AddToMyListRequest? request = null)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();

        ModelStorageRecord? record = await _repo.GetStorageRecordAsync(id);
        if (record is null) return NotFound();
        if (record.OwnerUserId != userId && !record.IsPublic) return Forbid();

        await _repo.AddToMyListAsync(userId, id, request?.CustomNote);
        return NoContent();
    }

    [HttpDelete("{id:int}/my-list")]
    public async Task<IActionResult> RemoveFromMyList(int id)
    {
        if (!TryGetCurrentUserId(out int userId)) return Unauthorized();
        bool removed = await _repo.RemoveFromMyListAsync(userId, id);
        return removed ? NoContent() : NotFound();
    }

    private string ResolveSafePath(string relativePath)
    {
        string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        string combined = Path.GetFullPath(Path.Combine(_baseStoragePath, normalized));
        if (!combined.StartsWith(_baseStoragePath + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid storage path.");
        }
        return combined;
    }

    private static void DeleteFileIfExists(string path)
    {
        if (System.IO.File.Exists(path))
        {
            System.IO.File.Delete(path);
        }
    }

    private static string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string cleaned = new(name.Where(c => !invalid.Contains(c)).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "model" : cleaned.Trim();
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        string? sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out userId);
    }
}
