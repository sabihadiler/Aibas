using System.Linq;
using System.Xml.Linq;
using BankTool.Application.Models.TreeNodes;

namespace BankTool.Application.Parsing
{
    public class XmlParserService
    {
        // PARSE XML
        public XmlTreeNode Parse(string xml)
        {
            XElement rootElement =
                XElement.Parse(xml);

            return BuildNode(
                rootElement,
                null,
                rootElement.Name.LocalName);
        }

        // RECURSIVE BUILD
        private XmlTreeNode BuildNode(
            XElement element,
            XmlTreeNode parent,
            string path)
        {
            var node =
                new XmlTreeNode
                {
                    Key =
                        element.Name.LocalName,

                    Parent =
                        parent,

                    FullPath =
                        path,

                    NodeType =
                        element.HasElements
                            ? "Element"
                            : "Value",

                    Value =
                        element.HasElements
                            ? ""
                            : element.Value
                };

            // ATTRIBUTES
            foreach (var attr in element.Attributes())
            {
                node.Children.Add(
                    new XmlTreeNode
                    {
                        Key =
                            "@" + attr.Name.LocalName,

                        Value =
                            attr.Value,

                        NodeType =
                            "Attribute",

                        Parent =
                            node,

                        FullPath =
                            path + "/@" + attr.Name.LocalName
                    });
            }

            // CHILD ELEMENTS
            foreach (var child in element.Elements())
            {
                node.Children.Add(
                    BuildNode(
                        child,
                        node,
                        path + "/" + child.Name.LocalName));
            }

            return node;
        }
    }
}