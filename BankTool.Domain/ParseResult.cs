using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankTool.Domain
{
    public class ParseResult
    {
        public bool Success { get; set; }

        public SwiftMessage? Data { get; set; }

        public string? ErrorMessage { get; set; }
    }
}