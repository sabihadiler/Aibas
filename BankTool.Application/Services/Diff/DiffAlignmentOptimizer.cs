using System;
using System.Collections.Generic;
using System.Linq;

namespace BankTool.Application.Comparison
{
    public class DiffAlignmentOptimizer
    {
        public List<DiffLine> Optimize(
            List<DiffLine> lines)
        {
            var result =
                new List<DiffLine>();

            int i = 0;

            while (i < lines.Count)
            {
                var current =
                    lines[i];

                // REMOVED + ADDED MATCH
                if (current.Type == DiffType.Removed &&
                    i + 1 < lines.Count &&
                    lines[i + 1].Type == DiffType.Added)
                {
                    var added =
                        lines[i + 1];

                    bool isSimilar =
                        AreSimilar(
                            current.Text,
                            added.Text);

                    if (isSimilar)
                    {
                        result.Add(
                            new DiffLine
                            {
                                Type =
                                    DiffType.Modified,

                                LeftIndex =
                                    current.LeftIndex,

                                RightIndex =
                                    added.RightIndex,

                                LeftText =
                                    current.Text,

                                RightText =
                                    added.Text,

                                Text =
                                    added.Text
                            });

                        i += 2;

                        continue;
                    }
                }

                result.Add(current);

                i++;
            }

            return result;
        }

        // SIMILARITY CHECK
        private bool AreSimilar(
            string left,
            string right)
        {
            if (string.IsNullOrWhiteSpace(left) ||
                string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            // LENGTH PROTECTION
            double lengthRatio =
                (double)Math.Min(
                    left.Length,
                    right.Length)
                /
                Math.Max(
                    left.Length,
                    right.Length);

            if (lengthRatio < 0.55)
            {
                return false;
            }

            // TOKEN OVERLAP
            var leftTokens =
                left.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

            var rightTokens =
                right.Split(
                    new[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries);

            int common =
                leftTokens.Intersect(
                    rightTokens).Count();

            int total =
                Math.Max(
                    leftTokens.Length,
                    rightTokens.Length);

            double similarity =
                (double)common / total;

            return similarity >= 0.60;
        }
    }
}