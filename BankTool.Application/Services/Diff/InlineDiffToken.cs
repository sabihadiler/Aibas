namespace BankTool.Application.Comparison
{
    public class InlineDiffToken
    {
        public string LeftText { get; set; } = "";

        public string RightText { get; set; } = "";

        public InlineDiffType Type { get; set; }
    }
}