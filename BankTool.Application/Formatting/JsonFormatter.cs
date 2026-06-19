using System.Text.Json;

namespace BankTool.Application.Formatting
{
    public class JsonFormatter
        : IContentFormatter
    {
        public string Format(string content)
        {
            try
            {
                using var document =
                    JsonDocument.Parse(content);

                return JsonSerializer.Serialize(
                    document,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    });
            }
            catch
            {
                return content;
            }
        }
    }
}