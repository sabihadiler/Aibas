using System;
using System.Collections.Generic;
using BankTool.Application.Comparison.Tokenizers;

namespace BankTool.Application.Comparison
{
    public class InlineDiffService
    {
        private readonly DiffTokenizerService _tokenizer;

        public InlineDiffService()
        {
            _tokenizer =
                new DiffTokenizerService();
        }

        public List<InlineDiffToken> Compare(
            string left,
            string right,
            CompareMode mode)
        {
            var result =
                new List<InlineDiffToken>();

            var leftTokens =
                _tokenizer.Tokenize(
                    left,
                    mode);

            var rightTokens =
                _tokenizer.Tokenize(
                    right,
                    mode);

            int max =
                Math.Max(
                    leftTokens.Count,
                    rightTokens.Count);

            for (int i = 0; i < max; i++)
            {
                string leftToken =
                    i < leftTokens.Count
                        ? leftTokens[i]
                        : "";

                string rightToken =
                    i < rightTokens.Count
                        ? rightTokens[i]
                        : "";

                // SAME
                if (leftToken == rightToken)
                {
                    result.Add(
                        new InlineDiffToken
                        {
                            LeftText = leftToken,
                            RightText = rightToken,
                            Type = InlineDiffType.Same
                        });

                    continue;
                }

                // REMOVED
                if (!string.IsNullOrWhiteSpace(leftToken))
                {
                    result.Add(
                        new InlineDiffToken
                        {
                            LeftText = leftToken,
                            RightText = "",
                            Type = InlineDiffType.Removed
                        });
                }

                // ADDED
                if (!string.IsNullOrWhiteSpace(rightToken))
                {
                    result.Add(
                        new InlineDiffToken
                        {
                            LeftText = "",
                            RightText = rightToken,
                            Type = InlineDiffType.Added
                        });
                }
            }

            return result;
        }
    }
}