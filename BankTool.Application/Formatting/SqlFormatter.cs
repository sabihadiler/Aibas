using System.Text.RegularExpressions;
using System.Linq;

namespace BankTool.Application.Formatting
{
    public class SqlFormatter
        : IContentFormatter
    {
        public string Format(string content)
        {
            // LINE ENDINGS
            content =
                content.Replace("\r", "");

            // SPLIT LINES
            var lines =
                content.Split('\n');

            // CLEAN EACH LINE
            var cleaned =
                lines.Select(line =>

                    Regex.Replace(
                        line,
                        @"\s+",
                        " ")
                    .Trim()

                );

            // REMOVE EMPTY LINES
            cleaned =
                cleaned.Where(
                    l => !string.IsNullOrWhiteSpace(l));

            // JOIN
            return string.Join(
                "\n",
                cleaned);
        }
    }
}