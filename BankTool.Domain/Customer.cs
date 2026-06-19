using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankTool.Domain
{
    public class Customer
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string IBAN { get; set; } = string.Empty;

        public string CustomerNumber { get; set; } = string.Empty;

        public string TaxNumber { get; set; } = string.Empty;

        public Address Address { get; set; }

    }
}
