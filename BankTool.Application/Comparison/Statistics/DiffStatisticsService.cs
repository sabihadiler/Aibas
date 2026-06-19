using BankTool.Application.Comparison.Tokenizers;

namespace BankTool.Application.Comparison.Statistics
{
    public class DiffStatisticsService
    {
        public DiffStatistics Calculate(
            List<DiffLine> diffLines,
            CompareMode mode)
        {
            var stats =
                new DiffStatistics();

            var tokenizer =
                new DiffTokenizerService();

            foreach (var line in diffLines)
            {
                // LINE STATS

                switch (line.Type)
                {
                    case DiffType.Same:
                        stats.CommonLines++;
                        break;

                    case DiffType.Added:
                        stats.AddedLines++;
                        break;

                    case DiffType.Removed:
                        stats.RemovedLines++;
                        break;

                    case DiffType.Modified:
                        stats.ModifiedLines++;
                        break;
                }

                // TOKEN STATS

                if (line.Type == DiffType.Same)
                {
                    var tokens =
                        tokenizer.Tokenize(
                            line.Text,
                            mode);

                    stats.CommonTokens +=
                        tokens.Count;
                }

                else if (line.Type == DiffType.Added)
                {
                    var tokens =
                        tokenizer.Tokenize(
                            line.RightText,
                            mode);

                    stats.AddedTokens +=
                        tokens.Count;
                }

                else if (line.Type == DiffType.Removed)
                {
                    var tokens =
                        tokenizer.Tokenize(
                            line.LeftText,
                            mode);

                    stats.RemovedTokens +=
                        tokens.Count;
                }

                else if (line.Type == DiffType.Modified)
                {
                    var leftTokens =
                        tokenizer.Tokenize(
                            line.LeftText,
                            mode);

                    var rightTokens =
                        tokenizer.Tokenize(
                            line.RightText,
                            mode);

                    int common =
                        leftTokens.Intersect(
                            rightTokens).Count();

                    stats.CommonTokens +=
                        common;

                    stats.AddedTokens +=
                        Math.Max(
                            0,
                            rightTokens.Count - common);

                    stats.RemovedTokens +=
                        Math.Max(
                            0,
                            leftTokens.Count - common);
                }
            }

            return stats;
        }
    }
}