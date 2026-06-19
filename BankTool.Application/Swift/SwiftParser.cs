using BankTool.Domain;
using System.Xml.Linq;

namespace BankTool.Application.Swift
{
    public class SwiftParser : ISwiftParser
    {
        public ParseResult Parse(string xml)
        {
            
            if (string.IsNullOrWhiteSpace(xml))
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "XML cannot be empty"
                };
            }

            XDocument doc;

            try
            {
                doc = XDocument.Parse(xml);
            }
            catch
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Invalid XML format"
                };
            }

            var root = doc.Root;

            if (root == null || root.Name != "Swift")
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Invalid XML format. Root must be 'Swift'"
                };
            }

            var customerNode = root.Element("Customer");

            if (customerNode == null)
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Customer node is missing"
                };
            }

            var name = customerNode.Element("Name")?.Value;
            var iban = customerNode.Element("IBAN")?.Value;

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Customer name is required"
                };
            }

            if (string.IsNullOrWhiteSpace(iban))
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Customer IBAN is required"
                };
            }

            var customer = new Customer
            {
                Name = name,
                IBAN = iban,
                CustomerNumber = customerNode.Element("CustomerNumber")?.Value ?? string.Empty,
                TaxNumber = customerNode.Element("TaxNumber")?.Value ?? string.Empty
            };

            var transactionNode = root.Element("Transaction");

            decimal.TryParse(transactionNode?.Element("Amount")?.Value, out var amount);
            DateTime.TryParse(transactionNode?.Element("Date")?.Value, out var date);

            if (amount <= 0)
            {
                return new ParseResult
                {
                    Success = false,
                    ErrorMessage = "Amount must be greater than 0"
                };
            }

            var transaction = new Transaction
            {
                Amount = amount,
                Currency = transactionNode?.Element("Currency")?.Value ?? string.Empty,
                Date = date == default ? DateTime.Now : date,
                Description = transactionNode?.Element("Description")?.Value ?? string.Empty,
                SenderIBAN = transactionNode?.Element("SenderIBAN")?.Value ?? string.Empty,
                ReceiverIBAN = transactionNode?.Element("ReceiverIBAN")?.Value ?? string.Empty
            };

            var bankNode = root.Element("Bank");

            var bank = new Bank
            {
                Name = bankNode?.Element("Name")?.Value ?? string.Empty,
                SwiftCode = bankNode?.Element("SwiftCode")?.Value ?? string.Empty,
                Country = bankNode?.Element("Country")?.Value ?? string.Empty
            };

            return new ParseResult
            {
                Success = true,
                Data = new SwiftMessage
                {
                    Customer = customer,
                    Transaction = transaction,
                    Bank = bank,
                    XmlData = xml
                }
            };
        }
    }
}