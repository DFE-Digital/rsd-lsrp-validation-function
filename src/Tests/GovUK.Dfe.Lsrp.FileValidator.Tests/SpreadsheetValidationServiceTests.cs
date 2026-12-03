using GovUK.Dfe.Lsrp.FileValidator.Models;
using GovUK.Dfe.Lsrp.FileValidator.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using RulesEngine.Models;
using System.Text.Json;
using Xunit.Abstractions;

namespace GovUK.Dfe.Lsrp.FileValidator.Tests;

public class SpreadsheetValidationServiceTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ValidateAsync_WhenSpreadsheetMapsMissing_ThrowsInvalidOperationException()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        IOptions<ValidationOptions> options = Options.Create(new ValidationOptions
        {
            SpreadsheetMaps = null,
            Workflows = [new Workflow()]
        });

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = [];

        MessageData messageData = new();
        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ValidateAsync(messageData, errors));

        Assert.Equal("Spreadsheet maps missing in configuration.", exception.Message);
    }

    [Fact]
    public async Task ValidateAsync_WhenWorkflowsMissing_ThrowsInvalidOperationException()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        IOptions<ValidationOptions> options = Options.Create(new ValidationOptions
        {
            SpreadsheetMaps = [new SpreadsheetMap()],
            Workflows = null
        });

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = [];

        MessageData messageData = new();

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ValidateAsync(messageData, errors));

        Assert.Equal("Workflows missing in configuration.", exception.Message);
    }

    [Fact]
    public async Task ValidateAsync_WhenFileStreamNull_ThrowsInvalidOperationException()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        IOptions<ValidationOptions> options = CreateEmptyValiationdOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = [];

        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Name = "LA1" } };

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ValidateAsync(messageData, errors));

        Assert.Equal("File stream null.", exception.Message);
    }

    [Fact]
    public async Task ValidateAsync_WhenSpreadsheetDataNull_ThrowsInvalidOperationException()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        fileProvider.GetFileAsync("testuri").Returns(new MemoryStream());
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        dataProvider.GetData(Arg.Any<Stream>(), Arg.Any<IEnumerable<SpreadsheetMap>>(), Arg.Any<IList<string>>())
            .Returns((IDictionary<string, object?>)null!);
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        IOptions<ValidationOptions> options = CreateEmptyValiationdOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = [];

        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Name = "LA1" } };

        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ValidateAsync(messageData, errors));

        Assert.Equal("Spreadsheet data null.", exception.Message);
    }

    [Fact]
    public async Task ValidateAsync_WhenNoErrors_CallsDataValidatorAndReturnsTrue()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        fileProvider.GetFileAsync("testuri").Returns(new MemoryStream());
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        IDictionary<string, object?> spreadsheetData = new Dictionary<string, object?> { ["Value"] = "test" };
        dataProvider.GetData(Arg.Any<Stream>(), Arg.Any<IEnumerable<SpreadsheetMap>>(), Arg.Any<IList<string>>())
            .Returns(spreadsheetData);
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        dataValidator.ValidateAsync(Arg.Any<object>(), Arg.Any<LocalAuthority>(), Arg.Any<IEnumerable<Workflow>>(), Arg.Any<IList<string>>()).Returns(true);
        IOptions<ValidationOptions> options = CreateEmptyValiationdOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = new();
        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Name = "LA1" } };

        bool result = await service.ValidateAsync(messageData, errors);

        Assert.True(result);
        await dataValidator.Received(1).ValidateAsync(spreadsheetData, messageData.LocalAuthority, Arg.Any<IEnumerable<Workflow>>(), errors);
    }

    [Fact]
    public async Task ValidateAsync_WhenDataProviderAddsErrors_DoesNotCallDataValidatorAndReturnsFalse()
    {
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        fileProvider.GetFileAsync("testuri").Returns(new MemoryStream());
        ISpreadsheetDataProvider dataProvider = Substitute.For<ISpreadsheetDataProvider>();
        IDictionary<string, object?> spreadsheetData = new Dictionary<string, object?> { ["Value"] = "test" };
        dataProvider.GetData(Arg.Any<Stream>(), Arg.Any<IEnumerable<SpreadsheetMap>>(), Arg.Any<IList<string>>())
            .Returns(call =>
            {
                IList<string> errorsArg = call.ArgAt<IList<string>>(2);
                errorsArg.Add("error");
                return spreadsheetData;
            });
        IDataValidator dataValidator = Substitute.For<IDataValidator>();
        IOptions<ValidationOptions> options = CreateEmptyValiationdOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = new();
        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Name = "LA1" } };

        bool result = await service.ValidateAsync(messageData, errors);

        Assert.False(result);
        Assert.Single(errors);
        await dataValidator.DidNotReceive().ValidateAsync(Arg.Any<object>(), Arg.Any<LocalAuthority>(), Arg.Any<IEnumerable<Workflow>>(), Arg.Any<IList<string>>());
    }

    [Fact]
    public async Task ValidateAsync_WithValidData_ReturnsTrue()
    {
        const string filename = "qr-test.xlsx";
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        string excelPath = Path.Combine(AppContext.BaseDirectory, filename);
        fileProvider.GetFileAsync("testuri").Returns(_ => new MemoryStream(File.ReadAllBytes(excelPath)));
        ISpreadsheetDataProvider dataProvider = new SpreadsheetDataProvider();

        IDataValidator dataValidator = new DataValidator(NullLogger<DataValidator>.Instance);

        IOptions<ValidationOptions> options = CreateValidationOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = new();
        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Code = "LA1", Name = "Local-Authority-1" } };

        bool result = await service.ValidateAsync(messageData, errors);

        output.WriteLine($"Validation result: {result}. Data: {JsonSerializer.Serialize(messageData)}. Errors: {string.Join(", ", errors)}");
        Assert.True(result);
        Assert.Empty(errors);
    }

    [Fact]
    public async Task ValidateAsync_WithMissingWorksheet_ReturnsFalse()
    {
        const string filename = "qr-test-x.xlsx";
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        string excelPath = Path.Combine(AppContext.BaseDirectory, filename);
        fileProvider.GetFileAsync("testuri").Returns(_ => new MemoryStream(File.ReadAllBytes(excelPath)));
        ISpreadsheetDataProvider dataProvider = new SpreadsheetDataProvider();

        TestLogger<DataValidator> logger = new(output);
        IDataValidator dataValidator = new DataValidator(logger);

        IOptions<ValidationOptions> options = CreateValidationOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = new();
        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Code = "LA1" } };
        bool result = await service.ValidateAsync(messageData, errors);

        output.WriteLine($"Validation result: {result}. Errors: {string.Join(", ", errors)}");
        Assert.False(result);
        Assert.NotEmpty(errors);
    }

    [Fact]
    public async Task ValidateAsync_WithWrongVersion_ReturnsFalse()
    {
        const string filename = "qr-test-wrong-version.xlsx";
        IFileProvider fileProvider = Substitute.For<IFileProvider>();
        string excelPath = Path.Combine(AppContext.BaseDirectory, filename);
        fileProvider.GetFileAsync("testuri").Returns(_ => new MemoryStream(File.ReadAllBytes(excelPath)));
        ISpreadsheetDataProvider dataProvider = new SpreadsheetDataProvider();

        TestLogger<DataValidator> logger = new(output);
        IDataValidator dataValidator = new DataValidator(logger);

        IOptions<ValidationOptions> options = CreateValidationOptions();

        IFilenameValidator filenameValidator = Substitute.For<IFilenameValidator>();
        filenameValidator.ValidateFilenameAsync("test.xlsx", Arg.Any<LocalAuthority>(), Arg.Any<List<string>>()).Returns(true);
        SpreadsheetValidationService service = new(filenameValidator, fileProvider, dataProvider, dataValidator, options);
        List<string> errors = new();
        MessageData messageData = new() { FileUri = "testuri", FileName = "test.xlsx", LocalAuthority = new LocalAuthority { Code = "LA1" } };
        bool result = await service.ValidateAsync(messageData, errors);

        output.WriteLine($"Validation result: {result}. Errors: {string.Join(", ", errors)}");
        Assert.False(result);
        Assert.NotEmpty(errors);
    }

    private static IOptions<ValidationOptions> CreateEmptyValiationdOptions()
        => Options.Create(new ValidationOptions
        {
            SpreadsheetMaps = [new SpreadsheetMap()],
            Workflows = [new Workflow()]
        });

    private static IOptions<ValidationOptions> CreateValidationOptions()
    {
        IConfigurationRoot configuration = new ConfigurationBuilder().AddJsonFile("validationoptions.json").Build();
        IConfigurationSection validationSection = configuration.GetSection("ValidationOptions");
        ValidationOptions validationOptions = validationSection.Get<ValidationOptions>() ?? throw new InvalidOperationException("ValidationOptions missing");
        return Options.Create(validationOptions);
    }
}