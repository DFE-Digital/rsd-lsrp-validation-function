using GovUK.Dfe.Lsrp.FileValidator.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public class DataValidator(IConfiguration config, ILogger<DataValidator> logger) : IDataValidator
{
    public bool Validate(dynamic data, LocalAuthority localAuthority, List<string> errors)
    {
        List<string> dataErrors = [];
        ValidateLocalAuthority(data.LocalAuthority, localAuthority.Code, dataErrors);
        ValidateVersion(data.SpreadsheetVersion, dataErrors);
        ValidateDataYear(data.DataYear, dataErrors);
        if (dataErrors.Count > 0)
        {
            errors.AddRange(dataErrors);
        }

        return dataErrors.Count == 0;
    }

    private void ValidateVersion(dynamic spreadsheetVersion, List<string> errors)
    {
        string? version = spreadsheetVersion as string;
        if (string.IsNullOrEmpty(version))
        {
            logger.LogWarning("SpreadsheetVersion is missing or empty.");
            errors.Add(GetMessage("SpreadsheetVersionIncorrectMessage"));
            return;
        }

        string expectedVersion = config["ExpectedSpreadsheetVersion"] ?? throw new InvalidOperationException("ExpectedSpreadsheetVersion is not configured");
        if (!string.Equals(version, expectedVersion, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("SpreadsheetVersion '{Version}' does not match expected version '{ExpectedVersion}'.", version, expectedVersion);
            errors.Add(GetMessage("SpreadsheetVersionIncorrectMessage"));
        }
    }

    private void ValidateLocalAuthority(dynamic localAuthority, string code, List<string> errors)
    {
        string? la = localAuthority as string;
        if (string.IsNullOrEmpty(la))
        {
            logger.LogWarning("LocalAuthority is missing or empty.");
            errors.Add(GetMessage("SpreadsheetLocalAuthorityMismatchMessage"));
            return;
        }

        string laCode = la.Split(' ')[0];
        if (!string.Equals(laCode, code, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("LocalAuthority code '{LaCode}' does not match expected code '{Code}'.", laCode, code);
            errors.Add(GetMessage("SpreadsheetLocalAuthorityMismatchMessage"));
            return;
        }
    }

    private void ValidateDataYear(dynamic dataYear, List<string> errors)
    {
        string? financialYear = dataYear as string;
        if (string.IsNullOrEmpty(financialYear))
        {
            logger.LogWarning("DataYear is missing or empty.");
            errors.Add(GetMessage("DataYearInvalidMessage"));
            return;
        }

        if (!Regex.IsMatch(financialYear, "^20\\d{2}-\\d{2} Quarterly Data$"))
        {
            logger.LogWarning("DataYear '{FinancialYear}' is not a valid year range.", financialYear);
            errors.Add(GetMessage("DataYearInvalidMessage"));
            return;
        }

        var startYear = int.Parse(financialYear[..4]);
        var endYear = int.Parse(financialYear.Substring(5, 2)) + 2000;
        if (endYear - startYear != 1)
        {
            logger.LogWarning("DataYear '{FinancialYear}' is not a consecutive year range.", financialYear);
            errors.Add(GetMessage("DataYearInvalidMessage"));
        }
    }
    private string GetMessage(string key) => config[key] ?? $"{key} undefined";
}
