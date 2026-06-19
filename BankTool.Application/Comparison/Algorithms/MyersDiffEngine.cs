using BankTool.Application.Formatting;
using System.Text.RegularExpressions;

namespace BankTool.Application.Comparison.Algorithms
{
    public class MyersDiffEngine
    {
        private string Normalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s))
                return "";

            // LOWER
            s =
                s.ToLower();

            // REMOVE SQL PUNCTUATION
            s =
                s.Replace(",", "")
                 .Replace(";", "");

            // NORMALIZE SPACES
            s =
                Regex.Replace(
                    s,
                    @"\s+",
                    " ");

            return s.Trim();
        }

        // MAIN
        public List<DiffLine> Compare(
            string leftContent,
            string rightContent,
            CompareMode mode)
        {
            // FORMAT
            var formatter =
                FormatterFactory.GetFormatter(mode);

            leftContent =
                formatter.Format(leftContent);

            rightContent =
                formatter.Format(rightContent);

            // SPLIT
            var left =
                leftContent
                    .Replace("\r", "")
                    .Split('\n');

            var right =
                rightContent
                    .Replace("\r", "")
                    .Split('\n');

            int m = left.Length;
            int n = right.Length;

            int[,] dp =
                new int[m + 1, n + 1];

            // BUILD DP
            for (int i = 1; i <= m; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    if (Normalize(left[i - 1]) ==
                        Normalize(right[j - 1]))
                    {
                        dp[i, j] =
                            dp[i - 1, j - 1] + 1;
                    }
                    else
                    {
                        dp[i, j] =
                            Math.Max(
                                dp[i - 1, j],
                                dp[i, j - 1]);
                    }
                }
            }

            var result =
                new List<DiffLine>();

            int x = m;
            int y = n;

            // BACKTRACK
            while (x > 0 && y > 0)
            {
                // SAME
                if (Normalize(left[x - 1]) ==
                    Normalize(right[y - 1]))
                {
                    result.Insert(
                        0,
                        new DiffLine
                        {
                            Type = DiffType.Same,

                            Text = left[x - 1],

                            LeftText = left[x - 1],

                            RightText = right[y - 1],

                            LeftIndex = x - 1,

                            RightIndex = y - 1
                        });

                    x--;
                    y--;
                }

                // REMOVED
                else if (dp[x - 1, y] >= dp[x, y - 1])
                {
                    result.Insert(
                        0,
                        new DiffLine
                        {
                            Type = DiffType.Removed,

                            Text = left[x - 1],

                            LeftText = left[x - 1],

                            RightText = "",

                            LeftIndex = x - 1,

                            RightIndex = -1
                        });

                    x--;
                }

                // ADDED
                else
                {
                    result.Insert(
                        0,
                        new DiffLine
                        {
                            Type = DiffType.Added,

                            Text = right[y - 1],

                            LeftText = "",

                            RightText = right[y - 1],

                            LeftIndex = -1,

                            RightIndex = y - 1
                        });

                    y--;
                }
            }

            // REMAINING LEFT
            while (x > 0)
            {
                result.Insert(
                    0,
                    new DiffLine
                    {
                        Type = DiffType.Removed,

                        Text = left[x - 1],

                        LeftText = left[x - 1],

                        RightText = "",

                        LeftIndex = x - 1,

                        RightIndex = -1
                    });

                x--;
            }

            // REMAINING RIGHT
            while (y > 0)
            {
                result.Insert(
                    0,
                    new DiffLine
                    {
                        Type = DiffType.Added,

                        Text = right[y - 1],

                        LeftText = "",

                        RightText = right[y - 1],

                        LeftIndex = -1,

                        RightIndex = y - 1
                    });

                y--;
            }

            return MergeModifiedLines(result);
        }

        // MERGE MODIFIED
        private List<DiffLine> MergeModifiedLines(
            List<DiffLine> diff)
        {
            var merged =
                new List<DiffLine>();

            int i = 0;

            while (i < diff.Count)
            {
                if (i < diff.Count - 1 &&
                    diff[i].Type == DiffType.Removed &&
                    diff[i + 1].Type == DiffType.Added)
                {
                    merged.Add(
                        new DiffLine
                        {
                            Type = DiffType.Modified,

                            LeftText =
                                diff[i].LeftText,

                            RightText =
                                diff[i + 1].RightText,

                            LeftIndex =
                                diff[i].LeftIndex,

                            RightIndex =
                                diff[i + 1].RightIndex
                        });

                    i += 2;

                    continue;
                }

                merged.Add(diff[i]);

                i++;
            }

            return merged;
        }
    }
}