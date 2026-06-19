using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace BankTool.Application.Comparison
{
    public class CompareService
    {
        public CompareResultContainer Compare(string left, string right)
        {
            var container = new CompareResultContainer();

            var sideBuilder = new SideBySideDiffBuilder(new Differ());
            var model = sideBuilder.BuildDiffModel(left ?? "", right ?? "");

            int count = Math.Max(model.NewText.Lines.Count, model.OldText.Lines.Count);

            for (int i = 0; i < count; i++)
            {
                var oldLine = i < model.OldText.Lines.Count ? model.OldText.Lines[i] : null;
                var newLine = i < model.NewText.Lines.Count ? model.NewText.Lines[i] : null;

                // ----------------------------------------------------
                // 1. GENERATE UNIFIED DIFF LINES
                // ----------------------------------------------------

                if (oldLine?.Type == ChangeType.Deleted)
                {
                    // Removed line only
                    container.UnifiedLines.Add(new UnifiedDiffLine
                    {
                        LeftLineNumber = oldLine.Position,
                        RightLineNumber = null,
                        Prefix = "- ",
                        Text = $"[-{oldLine.Text ?? ""}-]",
                        Status = "Removed"
                    });

                    // Detailed item for REMOVED
                    container.DetailedLines.Add(new DetailedDiffLine
                    {
                        LineNumber = oldLine.Position ?? 0,
                        Status = "REMOVED",
                        LeftText = $"[-{oldLine.Text ?? ""}-]",
                        RightText = ""
                    });
                }
                else if (newLine?.Type == ChangeType.Inserted)
                {
                    // Added line only
                    container.UnifiedLines.Add(new UnifiedDiffLine
                    {
                        LeftLineNumber = null,
                        RightLineNumber = newLine.Position,
                        Prefix = "+ ",
                        Text = $"[+{newLine.Text ?? ""}+]",
                        Status = "Added"
                    });

                    // Detailed item for ADDED
                    container.DetailedLines.Add(new DetailedDiffLine
                    {
                        LineNumber = newLine.Position ?? 0,
                        Status = "ADDED",
                        LeftText = "",
                        RightText = $"[+{newLine.Text ?? ""}+]"
                    });
                }
                else if (oldLine?.Type == ChangeType.Modified || newLine?.Type == ChangeType.Modified)
                {
                    // Modified - Show character difference using LCS
                    var oldText = oldLine?.Text ?? "";
                    var newText = newLine?.Text ?? "";
                    var detailed = BuildDetailedCharacterDiff(oldText, newText);

                    // Unified shows the old (removed) line followed immediately by new (added) line
                    container.UnifiedLines.Add(new UnifiedDiffLine
                    {
                        LeftLineNumber = oldLine?.Position,
                        RightLineNumber = null,
                        Prefix = "- ",
                        Text = detailed.Item1,
                        Status = "Removed"
                    });

                    container.UnifiedLines.Add(new UnifiedDiffLine
                    {
                        LeftLineNumber = null,
                        RightLineNumber = newLine?.Position,
                        Prefix = "+ ",
                        Text = detailed.Item2,
                        Status = "Added"
                    });

                    // Detailed item for REMOVED / ADDED split
                    container.DetailedLines.Add(new DetailedDiffLine
                    {
                        LineNumber = newLine?.Position ?? 0,
                        Status = "REMOVED / ADDED",
                        LeftText = detailed.Item1,
                        RightText = detailed.Item2
                    });
                }
                else if (newLine != null && newLine.Type != ChangeType.Imaginary)
                {
                    // Same line (or unchanged)
                    container.UnifiedLines.Add(new UnifiedDiffLine
                    {
                        LeftLineNumber = oldLine?.Position,
                        RightLineNumber = newLine.Position,
                        Prefix = "  ",
                        Text = newLine.Text ?? "",
                        Status = "Same"
                    });
                }
            }

            // ----------------------------------------------------
            // 2. GENERATE SIDE-BY-SIDE DIFF LINES
            // ----------------------------------------------------
            for (int i = 0; i < count; i++)
            {
                var oldLine = i < model.OldText.Lines.Count ? model.OldText.Lines[i] : null;
                var newLine = i < model.NewText.Lines.Count ? model.NewText.Lines[i] : null;

                var row = new SideBySideDiffLine();

                if (oldLine != null && oldLine.Type != ChangeType.Imaginary)
                {
                    row.LeftLineNumber = oldLine.Position;
                    if (oldLine.Type == ChangeType.Deleted)
                    {
                        row.LeftText = $"[-{oldLine.Text ?? ""}-]";
                        row.LeftStatus = "Removed";
                    }
                    else if (oldLine.Type == ChangeType.Modified)
                    {
                        var detailed = BuildDetailedCharacterDiff(oldLine.Text ?? "", newLine?.Text ?? "");
                        row.LeftText = detailed.Item1;
                        row.LeftStatus = "Removed";
                    }
                    else
                    {
                        row.LeftText = oldLine.Text ?? "";
                        row.LeftStatus = "Same";
                    }
                }
                else
                {
                    row.LeftLineNumber = null;
                    row.LeftText = "";
                    row.LeftStatus = "Imaginary";
                }

                if (newLine != null && newLine.Type != ChangeType.Imaginary)
                {
                    row.RightLineNumber = newLine.Position;
                    if (newLine.Type == ChangeType.Inserted)
                    {
                        row.RightText = $"[+{newLine.Text ?? ""}+]";
                        row.RightStatus = "Added";
                    }
                    else if (newLine.Type == ChangeType.Modified)
                    {
                        var detailed = BuildDetailedCharacterDiff(oldLine?.Text ?? "", newLine.Text ?? "");
                        row.RightText = detailed.Item2;
                        row.RightStatus = "Added";
                    }
                    else
                    {
                        row.RightText = newLine.Text ?? "";
                        row.RightStatus = "Same";
                    }
                }
                else
                {
                    row.RightLineNumber = null;
                    row.RightText = "";
                    row.RightStatus = "Imaginary";
                }

                container.SideBySideLines.Add(row);
            }

            return container;
        }

        // Precise character-level LCS comparison to highlight quote changes
        private Tuple<string, string> BuildDetailedCharacterDiff(string oldText, string newText)
        {
            if (oldText == newText)
                return Tuple.Create(oldText, newText);

            int[,] lcs = new int[oldText.Length + 1, newText.Length + 1];

            for (int i = 0; i <= oldText.Length; i++)
            {
                for (int j = 0; j <= newText.Length; j++)
                {
                    if (i == 0 || j == 0)
                        lcs[i, j] = 0;
                    else if (oldText[i - 1] == newText[j - 1])
                        lcs[i, j] = lcs[i - 1, j - 1] + 1;
                    else
                        lcs[i, j] = Math.Max(lcs[i - 1, j], lcs[i, j - 1]);
                }
            }

            List<string> oldParts = new List<string>();
            List<string> newParts = new List<string>();

            int x = oldText.Length;
            int y = newText.Length;

            while (x > 0 || y > 0)
            {
                if (x > 0 && y > 0 && oldText[x - 1] == newText[y - 1])
                {
                    oldParts.Insert(0, oldText[x - 1].ToString());
                    newParts.Insert(0, newText[y - 1].ToString());
                    x--;
                    y--;
                }
                else if (y > 0 && (x == 0 || lcs[x, y - 1] >= lcs[x - 1, y]))
                {
                    newParts.Insert(0, $"[+{newText[y - 1]}+]");
                    y--;
                }
                else if (x > 0 && (y == 0 || lcs[x - 1, y] >= lcs[x, y - 1]))
                {
                    oldParts.Insert(0, $"[-{oldText[x - 1]}-]");
                    x--;
                }
            }

            string oldResult = GroupHighlights(string.Concat(oldParts), "[-", "-]");
            string newResult = GroupHighlights(string.Concat(newParts), "[+", "+]");

            return Tuple.Create(oldResult, newResult);
        }

        private string GroupHighlights(string input, string prefix, string suffix)
        {
            string target = suffix + prefix; // Matches "-][" or "+]["
            while (input.Contains(target))
            {
                input = input.Replace(target, "");
            }
            return input;
        }
    }

    public class CompareResultContainer
    {
        public List<UnifiedDiffLine> UnifiedLines { get; set; } = new List<UnifiedDiffLine>();
        public List<DetailedDiffLine> DetailedLines { get; set; } = new List<DetailedDiffLine>();
        public List<SideBySideDiffLine> SideBySideLines { get; set; } = new List<SideBySideDiffLine>();
    }

    public class UnifiedDiffLine
    {
        public int? LeftLineNumber { get; set; }
        public int? RightLineNumber { get; set; }
        public string Prefix { get; set; } = "  ";
        public string Text { get; set; } = "";
        public string Status { get; set; } = "Same"; // "Same", "Added", "Removed"
    }

    public class DetailedDiffLine
    {
        public int LineNumber { get; set; }
        public string Status { get; set; } = ""; // "ADDED", "REMOVED", "REMOVED / ADDED"
        public string LeftText { get; set; } = "";
        public string RightText { get; set; } = "";
    }

    public class SideBySideDiffLine
    {
        public int? LeftLineNumber { get; set; }
        public int? RightLineNumber { get; set; }
        public string LeftText { get; set; } = "";
        public string RightText { get; set; } = "";
        public string LeftStatus { get; set; } = "Same"; // "Same", "Removed", "Imaginary"
        public string RightStatus { get; set; } = "Same"; // "Same", "Added", "Imaginary"
    }
}