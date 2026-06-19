using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BankTool.Domain
{
    public class Transaction
    {
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateTime Date { get; set; }
        public string Description { get; set; }
        public string SenderIBAN { get; set; }
        public string ReceiverIBAN { get; set; }
    }
}
