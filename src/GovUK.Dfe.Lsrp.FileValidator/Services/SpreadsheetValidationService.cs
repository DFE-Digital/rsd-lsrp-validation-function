using GovUK.Dfe.Lsrp.FileValidator.Models;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public class SpreadsheetValidationService(IFilenameValidator filenameValidator, IFileProvider fileProvider, ISpreadsheetDataProvider dataProvider, IDataValidator dataValidator)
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
                ErrorMessage = "Cover worksheet missing", // TODO use error messages from config
                DataMaps =
                [
                  new() { Name = "LocalAuthority", Cell = "B13" },
                  new() { Name = "SpreadsheetVersion", Cell = "C9" }
                ]
            },
            new()
            {
                Worksheet = "Quarterly Return Template",
                ErrorMessage = "Quarterly Return Template worksheet missing", // TODO use error messages from config
                DataMaps =
                [
                  new() { Name = "DataYear", Cell = "B5" }
                ],
                DataColumns =
                [
                  new() { ColumnName = "A", HasData = false, ErrorMessage = "Column A in the Quarterly Return Template worksheet (tab) must be empty" }, // TODO use error messages from config
                  new() { ColumnName = "B", HasData = true,  ErrorMessage = "Column B in the Quarterly Return Template worksheet (tab) cannot be empty" } // TODO use error messages from config
                ]
            }
        ];

        var data = dataProvider.GetData(stream, spreadsheetMaps, errors) ?? throw new InvalidOperationException("Spreadsheet data null.");

        return errors.Count == 0 && dataValidator.Validate(data, messageData.LocalAuthority!, errors);
    }
}
