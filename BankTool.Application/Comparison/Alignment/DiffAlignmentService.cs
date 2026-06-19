using BankTool.Application.Comparison.Similarity;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BankTool.Application.Comparison.Alignment
{
    public class DiffAlignmentService
    {
        // MAX DISTANCE
        private const int MaxLineDistance = 3;

        // MIN SIMILARITY
        private const double MinSimilarity = 0.70;

        // ALIGN
        public List<DiffLine> Align(
            List<DiffLine> rawDiff)
        {
            var result =
                new List<DiffLine>();

            int i = 0;

            while (i < rawDiff.Count)
            {
                var current =
                    rawDiff[i];

                // REMOVED + ADDED
                if (current.Type == DiffType.Removed)
                {
                    DiffLine? bestMatch = null;

                    double bestScore = 0;

                    int bestIndex = -1;

                    // SEARCH WINDOW
                    for (int j = i + 1;
                         j < rawDiff.Count && j <= i + 6;
                         j++)
                    {
                        var candidate =
                            rawDiff[j];

                        if (candidate.Type != DiffType.Added)
                            continue;

                        // LINE DISTANCE
                        int distance =
                            Math.Abs(
                                current.LeftIndex -
                                candidate.RightIndex);

                        // TOO FAR
                        if (distance > MaxLineDistance)
                            continue;

                        // TEXT SIMILARITY
                        double similarity =
                            SimilarityCalculator.Calculate(
                                current.LeftText,
                                candidate.RightText);

                        if (similarity > bestScore)
                        {
                            bestScore =
                                similarity;

                            bestMatch =
                                candidate;

                            bestIndex =
                                j;
                        }
                    }

                    // CONVERT TO MODIFIED
                    if (bestMatch != null &&
                        bestScore >= MinSimilarity)
                    {
                        result.Add(
                            new DiffLine
                            {
                                Type = DiffType.Modified,

                                LeftIndex =
                                    current.LeftIndex,

                                RightIndex =
                                    bestMatch.RightIndex,

                                LeftText =
                                    current.LeftText,

                                RightText =
                                    bestMatch.RightText
                            });

                        rawDiff.RemoveAt(bestIndex);
                    }
                    else
                    {
                        result.Add(current);
                    }
                }
                else
                {
                    result.Add(current);
                }

                i++;
            }

            return result;
        }
    }
}