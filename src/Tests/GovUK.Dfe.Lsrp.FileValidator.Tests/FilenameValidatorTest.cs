using GovUK.Dfe.Lsrp.FileValidator.Models;
using GovUK.Dfe.Lsrp.FileValidator.Services;
using Microsoft.Extensions.Configuration;
using Xunit.Abstractions;
using System.Text.Json;

namespace GovUK.Dfe.Lsrp.FileValidator.Tests;

public class FilenameValidatorTest(ITestOutputHelper output)
{
    private const string FilenamePrefix = "lsrp-quarterly-return-";
    private const string FilenameFormatIncorrectMessage = "FilenameFormatIncorrectMessage test";
    private const string LocalAuthorityMismatchMessage = "LocalAuthorityMismatchMessage test";
    private const string FileExtensionIncorrectMessage = "FileExtensionIncorrectMessage test";
    private static readonly IConfiguration configuration;

    static FilenameValidatorTest()
    {
        configuration = CreateConfiguration();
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
        var filename = $"{FilenamePrefix.ToUpper()}301-BARKING-AND-DAGENHAM.XLSX";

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
        Assert.Equal(FilenameFormatIncorrectMessage, errors[0]);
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
        Assert.Equal(LocalAuthorityMismatchMessage, errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForInvalidExtensionAsync()
    {
        // Arrange
        var filename = "lsrp-quarterly-return-September-2026-301-barking-and-dagenham.csv";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        var result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(FileExtensionIncorrectMessage, errors[0]);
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
        Assert.Equal(FilenameFormatIncorrectMessage, errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    [Fact]
    public async Task ValidateFilename_ShouldReturnFalseForFilenameWithIncorrectPrefixAsync()
    {
        // Arrange
        var filename = $"{FilenamePrefix}-September-2026-301-barking-and-dagenham.xlsx";

        // Act
        var validator = new FilenameValidator(configuration, new TestLogger<FilenameValidator>(output));
        List<string> errors = [];
        bool result = await validator.ValidateFilenameAsync(filename, new LocalAuthority { Code = "301", Name = "Barking and Dagenham" }, errors);

        // Assert
        Assert.False(result);
        Assert.NotEmpty(errors);
        Assert.Equal(FilenameFormatIncorrectMessage, errors[0]);
        output.WriteLine($"Errors: {string.Join(", ", errors)}");
    }

    private static IConfiguration CreateConfiguration()
    {
        using FileStream localSettingsStream = File.OpenRead("local.settings.json");
        using JsonDocument localSettings = JsonDocument.Parse(localSettingsStream);
        using MemoryStream valuesStream = new(JsonSerializer.SerializeToUtf8Bytes(localSettings.RootElement.GetProperty("Values")));

        return new ConfigurationBuilder()
            .AddJsonStream(valuesStream)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["LocalAuthorityMismatchMessage"] = LocalAuthorityMismatchMessage,
                ["FilenameFormatIncorrectMessage"] = FilenameFormatIncorrectMessage,
                ["FileExtensionIncorrectMessage"] = FileExtensionIncorrectMessage
            })

            .Build();
    }
}

