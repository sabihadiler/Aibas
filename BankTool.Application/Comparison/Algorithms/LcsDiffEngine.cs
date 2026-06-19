using System.Collections.Generic;
using BankTool.Application.Comparison.Rendering;

namespace BankTool.Application.Comparison.Algorithms
{
    public class LcsDiffEngine
    {
        public List<LcsDiffResult> Compare(
            List<string> left,
            List<string> right)
        {
            int m = left.Count;
            int n = right.Count;

            int[,] dp =
                new int[m + 1, n + 1];

            // BUILD DP MATRIX
            for (int i = 1; i <= m; i++)
            {
                for (int j = 1; j <= n; j++)
                {
                    if (left[i - 1] == right[j - 1])
                    {
                        dp[i, j] =
                            dp[i - 1, j - 1] + 1;
                    }
                    else
                    {
                        dp[i, j] =
                            System.Math.Max(
                                dp[i - 1, j],
                                dp[i, j - 1]);
                    }
                }
            }

            var result =
                new List<LcsDiffResult>();

            int x = m;
            int y = n;

            // BACKTRACK
            while (x > 0 && y > 0)
            {
                // SAME
                if (left[x - 1] == right[y - 1])
                {
                    result.Insert(
                        0,
                        new LcsDiffResult
                        {
                            Text = left[x - 1],
                            Type = UnifiedDiffType.Same
                        });

                    x--;
                    y--;
                }

                // REMOVED
                else if (dp[x - 1, y] >= dp[x, y - 1])
                {
                    result.Insert(
                        0,
                        new LcsDiffResult
                        {
                            Text = left[x - 1],
                            Type = UnifiedDiffType.Removed
                        });

                    x--;
                }

                // ADDED
                else
                {
                    result.Insert(
                        0,
                        new LcsDiffResult
                        {
                            Text = right[y - 1],
                            Type = UnifiedDiffType.Added
                        });

                    y--;
                }
            }

            // REMAINING LEFT
            while (x > 0)
            {
                result.Insert(
                    0,
                    new LcsDiffResult
                    {
                        Text = left[x - 1],
                        Type = UnifiedDiffType.Removed
                    });

                x--;
            }

            // REMAINING RIGHT
            while (y > 0)
            {
                result.Insert(
                    0,
                    new LcsDiffResult
                    {
                        Text = right[y - 1],
                        Type = UnifiedDiffType.Added
                    });

                y--;
            }

            return result;
        }
    }
}