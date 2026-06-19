namespace BankTool.Application.Comparison.Statistics
{
    public class DiffStatistics
    {
        public int CommonLines { get; set; }

        public int AddedLines { get; set; }

        public int RemovedLines { get; set; }

        public int ModifiedLines { get; set; }

        // TOKEN LEVEL

        public int CommonTokens { get; set; }

        public int AddedTokens { get; set; }

        public int RemovedTokens { get; set; }
    }
}