using System;
using System.Collections.Generic;
using System.Text;

namespace BankTool.Application.Formatting
{
    public class HtmlFormatter : IContentFormatter
    {
        public string Format(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return content;

            try
            {
                var sb = new StringBuilder();
                int indentLevel = 0;
                string indentString = "  "; // 2 spaces per indent level
                
                var voidElements = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "area", "base", "br", "col", "embed", "hr", "img", "input",
                    "link", "meta", "param", "source", "track", "wbr"
                };

                int i = 0;
                int len = content.Length;

                while (i < len)
                {
                    if (content[i] == '<')
                    {
                        int tagEnd = -1;
                        bool inDoubleQuotes = false;
                        bool inSingleQuotes = false;

                        for (int j = i + 1; j < len; j++)
                        {
                            char c = content[j];
                            if (c == '"' && !inSingleQuotes)
                            {
                                inDoubleQuotes = !inDoubleQuotes;
                            }
                            else if (c == '\'' && !inDoubleQuotes)
                            {
                                inSingleQuotes = !inSingleQuotes;
                            }
                            else if (c == '>' && !inDoubleQuotes && !inSingleQuotes)
                            {
                                tagEnd = j;
                                break;
                            }
                        }

                        if (tagEnd != -1)
                        {
                            string tag = content.Substring(i, tagEnd - i + 1);
                            i = tagEnd + 1;

                            string trimmedTag = tag.Trim();
                            string tagName = GetTagName(trimmedTag);
                            bool isClosing = trimmedTag.StartsWith("</");
                            bool isCommentOrDocType = trimmedTag.StartsWith("<!--") || trimmedTag.StartsWith("<!") || trimmedTag.StartsWith("<?");
                            bool isSelfClosing = isCommentOrDocType || trimmedTag.EndsWith("/>") || voidElements.Contains(tagName);

                            if (isClosing)
                            {
                                indentLevel = Math.Max(0, indentLevel - 1);
                                AppendIndent(sb, indentLevel, indentString);
                                sb.AppendLine(tag);
                            }
                            else if (isSelfClosing)
                            {
                                AppendIndent(sb, indentLevel, indentString);
                                sb.AppendLine(tag);
                            }
                            else
                            {
                                AppendIndent(sb, indentLevel, indentString);
                                sb.AppendLine(tag);
                                indentLevel++;
                            }
                            continue;
                        }
                    }

                    int searchStart = (content[i] == '<') ? i + 1 : i;
                    int nextTagStart = content.IndexOf('<', searchStart);
                    if (nextTagStart == -1)
                    {
                        string text = content.Substring(i).Trim();
                        if (!string.IsNullOrEmpty(text))
                        {
                            AppendIndent(sb, indentLevel, indentString);
                            sb.AppendLine(text);
                        }
                        break;
                    }
                    else
                    {
                        string text = content.Substring(i, nextTagStart - i).Trim();
                        if (!string.IsNullOrEmpty(text))
                        {
                            AppendIndent(sb, indentLevel, indentString);
                            sb.AppendLine(text);
                        }
                        i = nextTagStart;
                    }
                }

                return sb.ToString().TrimEnd();
            }
            catch
            {
                return content; // Fallback to raw content if formatting throws an exception
            }
        }

        private string GetTagName(string tag)
        {
            tag = tag.Trim('<', '>', '/').Trim();
            int spaceIdx = tag.IndexOf(' ');
            if (spaceIdx > 0)
            {
                return tag.Substring(0, spaceIdx);
            }
            return tag;
        }

        private void AppendIndent(StringBuilder sb, int level, string indentString)
        {
            for (int i = 0; i < level; i++)
            {
                sb.Append(indentString);
            }
        }
    }
}
