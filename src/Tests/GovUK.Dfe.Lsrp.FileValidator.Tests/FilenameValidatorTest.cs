using GovUK.Dfe.Lsrp.FileValidator.Models;
using GovUK.Dfe.Lsrp.FileValidator.Services;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;
using System.Text.Json;

namespace GovUK.Dfe.Lsrp.FileValidator.Tests;

public class FilenameValidatorTest(ITestOutputHelper output)
{
    private static readonly IConfiguration configuration;
    private static readonly string FilenamePrefix;

    static FilenameValidatorTest()
    {
        configuration = CreateConfiguration();
        FilenamePrefix = configuration["FilenamePrefix"]!;
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnTrueForValidFilenameAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}301-barking-and-dagenham.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.True(result);
        Assert.Empty(errors);
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnTrueForValidUppercaseFilenameAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}301-BARKING-AND-DAGENHAM.XLSX";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.True(result);
        Assert.Empty(errors);
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForInvalidFilenameAsync()
    {
        // Arrange
        var filename = "invalid-filename.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        var result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["FilenameFormatIncorrectMessage"], errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForNonMatchingLocalAuthorityAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}999-invalid-local-authority.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        var result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["LocalAuthorityMismatchMessage"], errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForInvalidExtensionAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}September-2026-301-barking-and-dagenham.csv";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        var result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["FileExtensionIncorrectMessage"], errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForShortFilenameAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["FilenameFormatIncorrectMessage"], errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForFilenameWithIncorrectPrefixAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}September-2026-801-bristol-city-of.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "999" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["LocalAuthorityMismatchMessage"], errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForDoubleHyphenFilenameAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}-301-barking-and-dagenham.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(configuration["FilenameFormatIncorrectMessage"], errors[0]);
    }

    private static IConfiguration CreateConfiguration()
    {
        using FileStream errorMessagesStream = File.OpenRead("errormessages.json");
        using JsonDocument errorMessages = JsonDocument.Parse(errorMessagesStream);
        using MemoryStream errorMessagesStreamMemory = new(JsonSerializer.SerializeToUtf8Bytes(errorMessages.RootElement));

        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["FilenamePrefix"] = "lsrp-quarterly-return-"
            })
            .AddJsonStream(errorMessagesStreamMemory);

        return builder.Build();
    }
}

