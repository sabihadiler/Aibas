using BankTool.Application.Comparison;

namespace BankTool.Application.Comparison
{
    public class DiffLine
    {
        // OLD STYLE
        public string Text { get; set; } = "";

        // INLINE DIFF
        public string LeftText { get; set; } = "";

        public string RightText { get; set; } = "";

        public DiffType Type { get; set; }

        public int LeftIndex { get; set; }

        public int RightIndex { get; set; }
    }
}