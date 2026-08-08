using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Xunit;
using FileStorageApp.Controllers;

namespace FileStorageApp.Tests
{
    public class UploadTests
    {
        [Fact]
        public async Task Upload_Returns_500_When_ConfigurationMissing()
        {
            // Arrange: empty configuration (simulates Key Vault not providing secrets)
            var configuration = new ConfigurationBuilder().Build();
            var controller = new WeatherForecastController(configuration);

            // Create a small in-memory file
            var content = "Hello world";
            var bytes = Encoding.UTF8.GetBytes(content);
            await using var stream = new MemoryStream(bytes);
            IFormFile formFile = new FormFile(stream, 0, bytes.Length, "file", "test.txt")
            {
                Headers = new HeaderDictionary(),
                ContentType = "text/plain"
            };

            // Act
            var result = await controller.Upload(formFile);

            // Assert
            var objResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objResult.StatusCode);
            Assert.NotNull(objResult.Value);

            // The controller returns an anonymous object with an 'error' property when configuration is missing
            var errorProp = objResult.Value.GetType().GetProperty("error");
            Assert.NotNull(errorProp);
            var errorValue = errorProp.GetValue(objResult.Value) as string;
            Assert.False(string.IsNullOrWhiteSpace(errorValue));
        }

        [Fact]
        public async Task Upload_Returns_BadRequest_When_FileIsNull()
        {
            // Arrange
            var configuration = new ConfigurationBuilder().Build();
            var controller = new WeatherForecastController(configuration);

            // Act
            var result = await controller.Upload(null);

            // Assert
            var badResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("No file uploaded.", badResult.Value);
        }

        [Fact]
        public async Task Upload_Returns_500_When_StorageOrDbInvalid()
        {
            // Arrange: configuration contains keys but values are invalid (simulate failure during upload/insert)
            var inMemConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new[] {
                    new KeyValuePair<string,string>("StorageConnectionString", "UseDevelopmentStorage=true"),
                    new KeyValuePair<string,string>("DbConnectionString", "Server=.;Database=nonexistent;User Id=sa;Password=wrong;")
                })
                .Build();

            var controller = new WeatherForecastController(inMemConfig);

            var content = "Hello world";
            var bytes = Encoding.UTF8.GetBytes(content);
            await using var stream = new MemoryStream(bytes);
            IFormFile formFile = new FormFile(stream, 0, bytes.Length, "file", "test.txt")
            {
                Headers = new HeaderDictionary(),
                ContentType = "text/plain"
            };

            // Act
            var result = await controller.Upload(formFile);

            // Assert: should be 500 due to inability to contact storage or DB
            var objResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objResult.StatusCode);
        }
    }
}
