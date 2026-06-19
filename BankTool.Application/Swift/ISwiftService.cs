using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BankTool.Domain;

namespace BankTool.Application.Swift
{
    public interface ISwiftService
    {
        ParseResult Process(string xml);
    }
}
