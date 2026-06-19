using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BankTool.Domain;

namespace BankTool.Application.Swift
{
    public class SwiftService : ISwiftService
    {
        private readonly ISwiftParser _parser;

        public SwiftService(ISwiftParser parser)
        {
            _parser = parser;
        }

        public ParseResult Process(string xml)
        {
            return _parser.Parse(xml);
        }
    }
}

