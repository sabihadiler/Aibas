using System.Text;
using System.Text.Json;
using BankTool.Application.Models.TreeNodes;

namespace BankTool.Application.Parsing
{
    public class JsonTreeSerializer
    {
        public string Serialize(JsonTreeNode node)
        {
            StringBuilder builder =
                new StringBuilder();

            BuildJson(node, builder, 0);

            return builder.ToString();
        }

        private void BuildJson(
            JsonTreeNode node,
            StringBuilder builder,
            int indent)
        {
            string padding =
                new string(' ', indent * 4);

            switch (node.NodeType)
            {
                case JsonNodeType.Object:

                    builder.AppendLine("{");

                    for (int i = 0; i < node.Children.Count; i++)
                    {
                        JsonTreeNode child =
                            node.Children[i];

                        builder.Append(
                            $"{padding}    \"{child.Key}\": ");

                        BuildJsonValue(
                            child,
                            builder,
                            indent + 1);

                        if (i < node.Children.Count - 1)
                        {
                            builder.Append(",");
                        }

                        builder.AppendLine();
                    }

                    builder.Append($"{padding}}}");

                    break;

                case JsonNodeType.Array:

                    builder.AppendLine("[");

                    for (int i = 0; i < node.Children.Count; i++)
                    {
                        JsonTreeNode child =
                            node.Children[i];

                        builder.Append($"{padding}    ");

                        BuildJsonValue(
                            child,
                            builder,
                            indent + 1);

                        if (i < node.Children.Count - 1)
                        {
                            builder.Append(",");
                        }

                        builder.AppendLine();
                    }

                    builder.Append($"{padding}]");

                    break;

                default:

                    BuildPrimitive(
                        node,
                        builder);

                    break;
            }
        }

        private void BuildJsonValue(
            JsonTreeNode node,
            StringBuilder builder,
            int indent)
        {
            if (node.NodeType == JsonNodeType.Object ||
                node.NodeType == JsonNodeType.Array)
            {
                BuildJson(node, builder, indent);
            }
            else
            {
                BuildPrimitive(node, builder);
            }
        }

        private void BuildPrimitive(
            JsonTreeNode node,
            StringBuilder builder)
        {
            switch (node.NodeType)
            {
                case JsonNodeType.String:

                    builder.Append(JsonSerializer.Serialize(node.Value, new JsonSerializerOptions
                    {
                        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                    }));

                    break;

                case JsonNodeType.Number:
                case JsonNodeType.Boolean:

                    builder.Append(node.Value);

                    break;

                case JsonNodeType.Null:

                    builder.Append("null");

                    break;
            }
        }
    }
}