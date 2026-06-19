using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankTool.Domain
{
    public class Address
    {
        public List<string>? Lines { get; set; }
        public string? City { get; set; }
        public string? Country { get; set; }
    }
}