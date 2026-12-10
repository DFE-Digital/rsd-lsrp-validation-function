using GovUK.Dfe.Lsrp.FileValidator.Models;
using Microsoft.Extensions.Configuration;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public class SpreadsheetValidationService(IFilenameValidator filenameValidator, IFileProvider fileProvider, ISpreadsheetDataProvider dataProvider, IDataValidator dataValidator, IConfiguration config)
    : ISpreadsheetValidationService
{
    public async Task<bool> ValidateAsync(MessageData messageData, List<string> errors)
    {
        var filenameValid = await filenameValidator.ValidateFilenameAsync(messageData.FileName!, messageData.LocalAuthority!, errors);
        if (!filenameValid)
        {
            return false;
        }

        using Stream stream = await fileProvider.GetFileAsync(messageData.FileUri!) ?? throw new InvalidOperationException("File stream null.");

        IEnumerable<SpreadsheetMap> spreadsheetMaps =
        [
            new() 
            { 
                Worksheet = "Cover", 
                ErrorMessage = GetMessage("CoverWorksheetMissingMessage"),
                DataMaps =
                [
                  new() { Name = "LocalAuthority", Cell = "B13" },
                  new() { Name = "SpreadsheetVersion", Cell = "C9" }
                ]
            },
            new()
            {
                Worksheet = "Quarterly Return Template",
                ErrorMessage = GetMessage("QuarterlyReturnTemplateWorksheetMissingMessage"),
                DataMaps =
                [
                  new() { Name = "DataYear", Cell = "B5" }
                ],
                DataColumns =
                [
                  new() { ColumnName = "A", HasData = false, ErrorMessage = GetMessage("ColumnAMustBeEmptyMessage") },
                  new() { ColumnName = "B", HasData = true,  ErrorMessage = GetMessage("ColumnBCannotBeEmptyMessage") }
                ]
            }
        ];

        var data = dataProvider.GetData(stream, spreadsheetMaps, errors) ?? throw new InvalidOperationException("Spreadsheet data null.");

        return errors.Count == 0 && dataValidator.Validate(data, messageData.LocalAuthority!, errors);
    }

    private string GetMessage(string key) => config[key] ?? $"{key} undefined";
}
