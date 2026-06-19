using BankTool.Application.Comparison.Algorithms;
using BankTool.Application.Comparison.Tokenizers;
using BankTool.Application.Comparison.Rendering;
using System.Collections.Generic;

namespace BankTool.Application.Comparison.Rendering
{
    public class UnifiedDiffRendererService
    {
        private readonly DiffTokenizerService _tokenizer;

        private readonly LcsDiffEngine _lcs;

        public UnifiedDiffRendererService()
        {
            _tokenizer =
                new DiffTokenizerService();

            _lcs =
                new LcsDiffEngine();
        }

        public List<UnifiedDiffLine> Build(
            string left,
            string right,
            CompareMode mode)
        {
            var result =
                new List<UnifiedDiffLine>();

            var leftLines =
                left.Replace("\r", "")
                    .Split('\n');

            var rightLines =
                right.Replace("\r", "")
                    .Split('\n');

            int max =
                System.Math.Max(
                    leftLines.Length,
                    rightLines.Length);

            for (int lineIndex = 0;
                 lineIndex < max;
                 lineIndex++)
            {
                string leftLine =
                    lineIndex < leftLines.Length
                        ? leftLines[lineIndex]
                        : "";

                string rightLine =
                    lineIndex < rightLines.Length
                        ? rightLines[lineIndex]
                        : "";

                var unifiedLine =
                    new UnifiedDiffLine();

                // TOKENIZE
                var leftTokens =
                    _tokenizer.Tokenize(
                        leftLine,
                        mode);

                var rightTokens =
                    _tokenizer.Tokenize(
                        rightLine,
                        mode);

                // ALIGN
                var aligned =
                    _lcs.Compare(
                        leftTokens,
                        rightTokens);

                // RENDER TOKENS
                foreach (var token in aligned)
                {
                    unifiedLine.Tokens.Add(
                        new UnifiedDiffToken
                        {
                            // IMPORTANT:
                            // tokenizer whitespace üretmediği için
                            // render sırasında spacing ekliyoruz
                            Text = token.Text + " ",

                            Type = token.Type
                        });
                }

                result.Add(unifiedLine);
            }

            return result;
        }
    }
}
