using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace GovUK.Dfe.Lsrp.FileValidator.Tests
{
    public class ConfigurationFactory
    {
        public static IConfiguration CreateConfiguration()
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
}
