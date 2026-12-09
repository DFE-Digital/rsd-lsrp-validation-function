using GovUK.Dfe.Lsrp.FileValidator.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;

namespace GovUK.Dfe.Lsrp.FileValidator.Services;

public class FileValidationResultService : IFileValidationResultService
{
    private const string MarkdownNewline = "\r";
    private readonly string TenantId;
    private readonly string FilesUrl;
    private readonly string ApiKey;
    private readonly IHttpClientFactory httpClientFactory;
    private readonly ILogger<FileValidationResultService> logger;

    public FileValidationResultService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<FileValidationResultService> logger)
    {
        this.httpClientFactory = httpClientFactory;
        this.logger = logger;

        TenantId = configuration["TenantId"]!;
        if (string.IsNullOrWhiteSpace(TenantId))
        {
            throw new ArgumentException("TenantId configuration is empty or whitespace");
        }

        FilesUrl = configuration["ValidationResultFilesUrl"]!;
        if (string.IsNullOrWhiteSpace(FilesUrl))
        {
            throw new ArgumentException("ValidationResultFilesUrl configuration is empty or whitespace");
        }

        ApiKey = configuration["ValidationResultApiKey"]!;
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            throw new ArgumentException("ValidationResultApiKey configuration is empty or whitespace");
        }
    }

    public async Task SendResultAsync(string fileId, bool isValid, IEnumerable<string> errors)
    {
        if (string.IsNullOrWhiteSpace(fileId)) throw new ArgumentException("FileId is empty or whitespace", nameof(fileId));

        HttpClient httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Add("X-Tenant-ID", TenantId);
        httpClient.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        FileValidationResultDto dto = new()
        {
            IsValid = isValid,
            Message = string.Join(MarkdownNewline, errors),
            Source = fileId
        };

        string? url = $"{FilesUrl}/{fileId}/validation-result";
        logger.LogInformation("Sending validation result to {Url} for file {FileId}. IsValid: {IsValid}, Errors: {Errors}.", url, fileId, isValid, dto.Message);
        HttpResponseMessage response = await httpClient.PostAsJsonAsync(url, dto);
        if (!response.IsSuccessStatusCode)
        {
            string responseContent = await response.Content.ReadAsStringAsync();
            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                logger.LogError("Probable WAF forbidden response when sending validation result for file {FileId}.", fileId);
            }
            else
            {
                logger.LogError("Failed to send validation result for file {FileId}. Status code: {StatusCode}.", fileId, response.StatusCode);
            }
            throw new HttpRequestException($"Failed to send validation result. Status code: {response.StatusCode}, Response: {Truncate(responseContent)}");
        }
    }

    private static string Truncate(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        const int maxLength = 200;
        return s.Length <= maxLength ? s : s[..maxLength] + "...";
    }
}
