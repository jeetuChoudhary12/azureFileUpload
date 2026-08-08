using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;
using System.IO;
using System.Data;
using System;
using System.Data.SqlClient;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;

namespace FileStorageApp.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public WeatherForecastController(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        [HttpGet(Name = "GetWeatherForecast")]
        public IEnumerable<WeatherForecast> Get()
        {
            return Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }

        // POST /WeatherForecast/upload
        [HttpPost("upload")]
        public async Task<IActionResult> Upload([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            var fileName = Path.GetFileName(file.FileName);
            var size = file.Length;
            var uploadedOn = DateTime.UtcNow;
            string? blobUrl = null; // set if you upload to blob storage

            var storageConnectionString = _configuration["filestoragestring"];
            var dbConnectionString = _configuration["connectionstring"];

            if (string.IsNullOrWhiteSpace(storageConnectionString) || string.IsNullOrWhiteSpace(dbConnectionString))
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = "StorageConnectionString or DbConnectionString not configured in Key Vault/Configuration." });
            }

            try
            {
                // Upload file to Azure Blob Storage
                var containerName = "files";
                var blobName = $"{Guid.NewGuid()}_{fileName}";
                var blobServiceClient = new BlobServiceClient(storageConnectionString);
                var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                await containerClient.CreateIfNotExistsAsync();

                var blobClient = containerClient.GetBlobClient(blobName);
                await using (var stream = file.OpenReadStream())
                {
                    await blobClient.UploadAsync(stream, overwrite: true);
                }

                blobUrl = blobClient.Uri.ToString();

                // Insert metadata into database with blob URL
                await using var conn = new SqlConnection(dbConnectionString);
                await conn.OpenAsync();

                await using var cmd = conn.CreateCommand();
                cmd.CommandText = @"INSERT INTO dbo.Files (FileName, Size, UploadedOn, BlobUrl)
                                    OUTPUT INSERTED.Id
                                    VALUES (@FileName, @Size, @UploadedOn, @BlobUrl);";
                cmd.Parameters.Add(new SqlParameter("@FileName", SqlDbType.NVarChar, 260) { Value = fileName });
                cmd.Parameters.Add(new SqlParameter("@Size", SqlDbType.BigInt) { Value = size });
                cmd.Parameters.Add(new SqlParameter("@UploadedOn", SqlDbType.DateTime2) { Value = uploadedOn });
                cmd.Parameters.Add(new SqlParameter("@BlobUrl", SqlDbType.NVarChar, -1) { Value = (object?)blobUrl ?? DBNull.Value });

                var result = await cmd.ExecuteScalarAsync();
                var insertedId = result != null && result != DBNull.Value ? Convert.ToInt64(result) : 0L;

                return Ok(new { Id = insertedId, FileName = fileName, Size = size, UploadedOn = uploadedOn, BlobUrl = blobUrl });
            }
            catch (Exception ex)
            {
                // log exception as appropriate
                return StatusCode(StatusCodes.Status500InternalServerError, new { error = ex.Message });
            }
        }
    }
}
