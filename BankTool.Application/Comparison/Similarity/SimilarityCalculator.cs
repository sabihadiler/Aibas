using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace BankTool.Application.Comparison.Similarity
{
    public static class SimilarityCalculator
    {
        // CALCULATE
        public static double Calculate(
            string left,
            string right)
        {
            // NORMALIZE
            left =
                Normalize(left);

            right =
                Normalize(right);

            // EMPTY
            if (string.IsNullOrWhiteSpace(left) &&
                string.IsNullOrWhiteSpace(right))
            {
                return 1.0;
            }

            // TOKENIZE
            var leftTokens =
                left.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

            var rightTokens =
                right.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

            // COMMON
            int common =
                leftTokens.Intersect(
                    rightTokens).Count();

            // MAX
            int max =
                Math.Max(
                    leftTokens.Length,
                    rightTokens.Length);

            if (max == 0)
                return 1.0;

            return (double)common / max;
        }

        // NORMALIZE
        private static string Normalize(
            string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            // LOWER
            text =
                text.ToLowerInvariant();

            // MULTIPLE SPACES
            text =
                Regex.Replace(
                    text,
                    @"\s+",
                    " ");

            // REMOVE SQL SYMBOL NOISE
            text =
                text.Replace("(", " ")
                    .Replace(")", " ")
                    .Replace(",", " ")
                    .Replace(";", " ")
                    .Replace("||", " ")
                    .Replace("=", " ")
                    .Replace("'", " ");

            // CLEAN AGAIN
            text =
                Regex.Replace(
                    text,
                    @"\s+",
                    " ");

            return text.Trim();
        }
    }
}