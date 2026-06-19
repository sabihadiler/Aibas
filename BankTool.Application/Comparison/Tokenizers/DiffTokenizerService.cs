using System.Text.RegularExpressions;
using System.Linq;
using BankTool.Application.Comparison.Tokenizers;

namespace BankTool.Application.Comparison.Tokenizers
{
    public class DiffTokenizerService
    {
        public List<string> Tokenize(
            string text,
            CompareMode mode)
        {
            return mode switch
            {
                CompareMode.Sql =>
                    TokenizeSql(text),

                CompareMode.Xml =>
                    TokenizeXml(text),

                CompareMode.Json =>
                    TokenizeJson(text),

                _ =>
                    DefaultTokenize(text)
            };
        }

        // SQL TOKENIZER
        private List<string> TokenizeSql(
            string text)
        {
            return Regex.Matches(
                text,

                // PROFESSIONAL SQL TOKENIZER
                @"[A-Za-z0-9_]+|""|'.*?'|<=|>=|<>|!=|:=|[(),.;=*+\-/]")

                .Cast<Match>()
                .Select(x => x.Value)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        // XML TOKENIZER
        private List<string> TokenizeXml(
            string text)
        {
            return Regex.Matches(
                text,
                @"(<[^>]+>|[^<]+)")
                .Cast<Match>()
                .Select(x => x.Value)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        // JSON TOKENIZER
        private List<string> TokenizeJson(
            string text)
        {
            return Regex.Matches(
                text,
                @"(""(\\.|[^""])*""|\{|\}|\[|\]|:|,|\w+)")
                .Cast<Match>()
                .Select(x => x.Value)
                .Where(x =>
                    !string.IsNullOrWhiteSpace(x))
                .ToList();
        }

        // DEFAULT
        private List<string> DefaultTokenize(
            string text)
        {
            return text
                .Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        }
    }
}