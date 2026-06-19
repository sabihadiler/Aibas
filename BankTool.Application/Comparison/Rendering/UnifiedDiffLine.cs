using System.Collections.Generic;

namespace BankTool.Application.Comparison.Rendering
{
    public class UnifiedDiffLine
    {
        public List<UnifiedDiffToken> Tokens
        {
            get;
            set;
        }
        =
        new List<UnifiedDiffToken>();
    }
}