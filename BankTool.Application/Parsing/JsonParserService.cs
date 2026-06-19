using System.Text.Json;
using BankTool.Application.Formatting;
using BankTool.Application.Models.TreeNodes;

namespace BankTool.Application.Parsing
{
    public class JsonParserService
    {
        // FORMATTER
        private readonly JsonFormatter _formatter;

        public JsonParserService()
        {
            _formatter =
                new JsonFormatter();
        }

        public JsonTreeNode Parse(string json)
        {
            // FORMAT FIRST
            string formattedJson =
                _formatter.Format(json);

            // PARSE
            JsonDocument document =
                JsonDocument.Parse(formattedJson);

            JsonElement rootElement =
                document.RootElement;

            JsonTreeNode rootNode =
                ParseElement(
                    rootElement,
                    "Root",
                    null,
                    "Root"
                );

            return rootNode;
        }

        private JsonTreeNode ParseElement(
            JsonElement element,
            string key,
            JsonTreeNode? parent,
            string fullPath)
        {
            JsonTreeNode node =
                new JsonTreeNode
                {
                    Key = key,
                    Parent = parent,
                    FullPath = fullPath
                };

            switch (element.ValueKind)
            {
                case JsonValueKind.Object:

                    node.NodeType =
                        JsonNodeType.Object;

                    foreach (JsonProperty property
                        in element.EnumerateObject())
                    {
                        JsonTreeNode childNode =
                            ParseElement(
                                property.Value,
                                property.Name,
                                node,
                                $"{fullPath}.{property.Name}"
                            );

                        node.Children.Add(childNode);
                    }

                    break;

                case JsonValueKind.Array:

                    node.NodeType =
                        JsonNodeType.Array;

                    int index = 0;

                    foreach (JsonElement item
                        in element.EnumerateArray())
                    {
                        JsonTreeNode childNode =
                            ParseElement(
                                item,
                                $"[{index}]",
                                node,
                                $"{fullPath}[{index}]"
                            );

                        node.Children.Add(childNode);

                        index++;
                    }

                    break;

                case JsonValueKind.String:

                    node.NodeType =
                        JsonNodeType.String;

                    node.Value =
                        element.GetString();

                    break;

                case JsonValueKind.Number:

                    node.NodeType =
                        JsonNodeType.Number;

                    node.Value =
                        element.ToString();

                    break;

                case JsonValueKind.True:

                case JsonValueKind.False:

                    node.NodeType =
                        JsonNodeType.Boolean;

                    node.Value =
                        element.GetBoolean()
                            .ToString();

                    break;

                case JsonValueKind.Null:

                    node.NodeType =
                        JsonNodeType.Null;

                    node.Value =
                        "null";

                    break;
            }

            return node;
        }
    }
}