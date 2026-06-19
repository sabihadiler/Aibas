using System.Collections.Generic;

namespace BankTool.Application.Models.TreeNodes
{
    public class XmlTreeNode
    {
        public string Key { get; set; }

        public string Value { get; set; }

        public string NodeType { get; set; }

        public string FullPath { get; set; }

        public XmlTreeNode Parent { get; set; }

        public List<XmlTreeNode> Children { get; set; }

        public XmlTreeNode()
        {
            Children =
                new List<XmlTreeNode>();
        }
    }
}