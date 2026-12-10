using GovUK.Dfe.Lsrp.FileValidator.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public class FilenameValidator(IConfiguration configuration, ILogger<FilenameValidator> logger) : IFilenameValidator
{
    public async Task<bool> ValidateFilenameAsync(string filename, LocalAuthority localAuthority, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(filename)) throw new ArgumentException("Filename cannot be null or whitespace.", nameof(filename));

        var expectedPrefix = configuration["FilenamePrefix"] ?? throw new InvalidOperationException("Expected filename prefix is not configured.");
        if (string.IsNullOrWhiteSpace(expectedPrefix))
        {
            throw new InvalidOperationException("Expected filename prefix is not configured.");
        }

        if (!filename.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Filename does not start with the expected prefix '{expectedPrefix}'.", expectedPrefix);
            errors.Add(GetMessage("FilenameFormatIncorrectMessage"));
            return false;
        }

        if (!filename.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Filename does not have the expected .xlsx extension.");
            errors.Add(GetMessage("FileExtensionIncorrectMessage"));
            return false;
        }

        LocalAuthority? la = GetLocalAuthority(filename, expectedPrefix);
        if (la == null || string.IsNullOrWhiteSpace(la.Code))
        {
            logger.LogWarning("Filename does not have the expected format.");
            errors.Add(GetMessage("FilenameFormatIncorrectMessage"));
            return false;
        }

        if (!string.Equals(localAuthority.Code, la.Code, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Local authority code {laCode} does not match that in message {messageLaCode}.", la.Code, localAuthority.Code);
            errors.Add(GetMessage("LocalAuthorityMismatchMessage"));
            return false;
        }

        return true;
    }

    private string GetMessage(string key) => configuration[key] ?? $"{key} undefined";

    private LocalAuthority? GetLocalAuthority(string filename, string expectedPrefix)
    {
        var extIndex = filename.LastIndexOf(".xlsx", StringComparison.OrdinalIgnoreCase);
        string la = filename[expectedPrefix.Length..extIndex];
        logger.LogInformation("Extracted local authority: {la}.", la);
        if (string.IsNullOrWhiteSpace(la))
        {
            logger.LogWarning("Local authority not found in filename.");
            return null;
        }

        var parts = la.Split('-');
        if (parts.Length < 2)
        {
            logger.LogWarning("Local authority format in filename is invalid: {la}.", la);
            return null;
        }

        var laCode = parts[0];
        string laName = string.Join("-", parts[1..]);
        logger.LogInformation("Extracted local authority code: {laCode}, local authority name: {laName} from filename.", laCode, laName);

        return new LocalAuthority { Code = laCode, Name = laName };
    }
}