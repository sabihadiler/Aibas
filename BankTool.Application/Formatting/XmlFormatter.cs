using System.Xml;
using System.Xml.Linq;

namespace BankTool.Application.Formatting
{
    public class XmlFormatter
        : IContentFormatter
    {
        public string Format(string content)
        {
            try
            {
                var document =
                    XDocument.Parse(content);

                return document.ToString();
            }
            catch
            {
                return content;
            }
        }
    }
}