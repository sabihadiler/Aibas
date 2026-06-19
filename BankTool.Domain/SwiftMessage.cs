using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankTool.Domain
{
    public class SwiftMessage
    {
        public Customer Customer { get; set; }
        public Transaction Transaction { get; set; }
        public Bank Bank { get; set; }
        public string XmlData { get; set; }
    }
}
