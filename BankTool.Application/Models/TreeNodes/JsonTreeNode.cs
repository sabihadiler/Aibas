using System.Collections.Generic;

namespace BankTool.Application.Models.TreeNodes
{
    public class JsonTreeNode
    {
        public string Key { get; set; }

        public string Value { get; set; }

        public JsonNodeType NodeType { get; set; }

        public List<JsonTreeNode> Children { get; set; }

        public JsonTreeNode Parent { get; set; }

        public string FullPath { get; set; }

        public JsonTreeNode()
        {
            Children = new List<JsonTreeNode>();
        }
    }
}