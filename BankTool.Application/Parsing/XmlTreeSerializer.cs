using System.Text;
using System.Xml;
using BankTool.Application.Models.TreeNodes;

namespace BankTool.Application.Parsing
{
    public class XmlTreeSerializer
    {
        public string Serialize(
            XmlTreeNode node)
        {
            StringBuilder builder =
                new StringBuilder();

            using XmlWriter writer =
                XmlWriter.Create(
                    builder,
                    new XmlWriterSettings
                    {
                        Indent = true,
                        OmitXmlDeclaration = true
                    });

            WriteNode(writer, node);

            writer.Flush();

            return builder.ToString();
        }

        private void WriteNode(
            XmlWriter writer,
            XmlTreeNode node)
        {
            writer.WriteStartElement(node.Key);

            // VALUE NODE
            if (node.Children.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(node.Value))
                {
                    writer.WriteString(node.Value);
                }
            }
            else
            {
                foreach (XmlTreeNode child in node.Children)
                {
                    WriteNode(writer, child);
                }
            }

            writer.WriteEndElement();
        }
    }
}
