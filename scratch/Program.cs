using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

class Program
{
    static void Main()
    {
        string b64 = "AxcDAACNBAAAAAAAgDxtZXRhIGh0dHAtZXF1aXY9IkNvbnRlbnQtVHlwZSIEAACAIGOUkj0idGV4dC9odG1sOyBjaGFyc2V0PXV0Zi04Ij4AAACAIDxib2R5IGJnY29sb3I9ImUzY2ZhYyIgc3R5bGU9IgJAAIFmkZItV2VpZ2h0OjYwMDsDmFNpemU6MTJwdNQMZmFtaWx5AAAIoDpUYWhvbWEsIHNlcmlmU2Fuc1MiT01vbm9zcGFjZRPCclBBQIg+PGJywT9jMZJlEdt0YWJsZWBFEndpZHRoPSJRMyI+PHQS22QgYQAEIIBsaWduPSJsZWZ0Ed5pbWcgc3JjPSJoMTc6Ly93d3cudmEAAACKa2lmYmFuay5jb20udHIvaW1hZ2VzL2Rlc/EYLwh8bG9nINAPo28ucG5nEd4vdGQ+PC8yGS8jddHsVjhWOCN1aEV3aGl0cQYV8zcwMBHedNZIIZxye0ZU7zhxfCADmEM+Oml0ca9jINsMQ3GvYnJpImhFZmNiMDQhZ2dUOCI+QAAAgMSwYWRlICF7ZWJpIGFrxLHFn8SxIGJhxZ9sYXTEsWxk/BmhgMSx4Yd22jIZInlUONOholE8dHNKFfM5MCUBYG9yZGUR9TABYWVsbHBhZGTgPwCAaW5nPSIlA0Jm9oFDPvVFVO9ed1Z40LcWxLBsZ2lsaSBwZXJzb25lbGkA4A+CbiBkaWtrYXRpbmUgIe+HbH4xoME/NBltfvRtY2V2YWLxPDogTXVzAgAGwHQhT0lhZGV5aUthYnVsRXR0aeCHIPRtYcOnxLFrbGFtYXPzPBwAAIBva+qHfNptfjQuMDYuMjAyNiAxNjoyNjo1NyDFnnViZTogAAAAsFMwMDMzMCBLdWxsYW7EsWPEsTogVkIzNzQ3ODwieYAwHmJ2AyDActShMQdhpPFUOAFgZ1WaCVQ+Tm90OiBCdSBvdJG3dGlrIGfDtm4hJAAAgIppbGVuIGJpciBtYWlsZGlyLiBMw7x0ZjHGYyEHcKJ7ecSxdQAAgCH3eumHLyN10ewgeRovYm9keT4=";
        
        byte[] bytes = Convert.FromBase64String(b64);
        byte[] decomp = Decompress(bytes);
        string decompText = Encoding.UTF8.GetString(decomp);
        
        string formatted = FormatHtml(decompText);
        
        Console.WriteLine("--- Formatted HTML ---");
        Console.WriteLine(formatted);
        Console.WriteLine("----------------------");

        // Additional edge case tests
        Console.WriteLine("\n--- Edge Case 1: Stray < and comments ---");
        string edgeCase1 = "<html><!-- test comment --><body>a < b and c > d</body></html>";
        Console.WriteLine(FormatHtml(edgeCase1));

        Console.WriteLine("\n--- Edge Case 2: Attribute with > inside quotes ---");
        string edgeCase2 = "<html><input value=\"a > b\" /></html>";
        Console.WriteLine(FormatHtml(edgeCase2));
    }
    
    static string FormatHtml(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return content;

        try
        {
            var sb = new StringBuilder();
            int indentLevel = 0;
            string indentString = "  ";
            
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
            return content;
        }
    }

    static string GetTagName(string tag)
    {
        tag = tag.Trim('<', '>', '/').Trim();
        int spaceIdx = tag.IndexOf(' ');
        if (spaceIdx > 0)
        {
            return tag.Substring(0, spaceIdx);
        }
        return tag;
    }

    static void AppendIndent(StringBuilder sb, int level, string indentString)
    {
        for (int i = 0; i < level; i++)
        {
            sb.Append(indentString);
        }
    }

    public static int sizeDecompressed(byte[] source)
    {
        if (source == null || source.Length < 3) return 0;
        return ((source[0] & 2) == 2) ? BitConverter.ToInt32(source, 5) : source[2];
    }

    public static int headerLen(byte[] source)
    {
        if (source == null || source.Length == 0) return 0;
        return ((source[0] & 2) == 2) ? 9 : 3;
    }

    public static byte[] Decompress(byte[] source)
    {
         int num = sizeDecompressed(source);
         int num2 = headerLen(source);
         int num3 = 0;
         uint num4 = 1u;
         byte[] array = new byte[num];
         int[] array2 = new int[4096];
         byte[] array3 = new byte[4096];
         int num5 = num - 6 - 4 - 1;
         int num6 = -1;
         int num7 = 0;
         if ((source[0] & 1) != 1)
         {
             byte[] array4 = new byte[num];
             Array.Copy(source, headerLen(source), array4, 0, num);
             return array4;
         }
     
         try
         {
             while (true)
             {
                 if (num4 == 1)
                 {
                     num4 = (uint)(source[num2] | (source[num2 + 1] << 8) | (source[num2 + 2] << 16) | (source[num2 + 3] << 24));
                     num2 += 4;
                     if (num3 <= num5)
                     {
                         num7 = source[num2] | (source[num2 + 1] << 8) | (source[num2 + 2] << 16);
                     }
                 }
         
                 if ((num4 & 1) == 1)
                 {
                     num4 >>= 1;
                     int num8 = (num7 >> 4) & 0xFFF;
                     int num9 = array2[num8];
                     int num10;
                     if (((uint)num7 & 0xFu) != 0)
                     {
                         num10 = (num7 & 0xF) + 2;
                         num2 += 2;
                     }
                     else
                     {
                         num10 = source[num2 + 2];
                         num2 += 3;
                     }
         
                     array[num3] = array[num9];
                     array[num3 + 1] = array[num9 + 1];
                     array[num3 + 2] = array[num9 + 2];
                     for (int i = 3; i < num10; i++)
                     {
                         array[num3 + i] = array[num9 + i];
                     }
         
                     num3 += num10;
                     num7 = array[num6 + 1] | (array[num6 + 2] << 8) | (array[num6 + 3] << 16);
                     while (num6 < num3 - num10)
                     {
                         num6++;
                         num8 = ((num7 >> 12) ^ num7) & 0xFFF;
                         array2[num8] = num6;
                         array3[num8] = 1;
                         num7 = ((num7 >> 8) & 0xFFFF) | (array[num6 + 3] << 16);
                     }
         
                     num6 = num3 - 1;
                     num7 = source[num2] | (source[num2 + 1] << 8) | (source[num2 + 2] << 16);
                 }
                 else
                 {
                     if (num3 > num5)
                     {
                         break;
                     }
         
                     array[num3] = source[num2];
                     num3++;
                     num2++;
                     num4 >>= 1;
                     while (num6 < num3 - 3)
                     {
                         num6++;
                         int num11 = array[num6] | (array[num6 + 1] << 8) | (array[num6 + 2] << 16);
                         int num8 = ((num11 >> 12) ^ num11) & 0xFFF;
                         array2[num8] = num6;
                         array3[num8] = 1;
                     }
         
                     num7 = ((num7 >> 8) & 0xFFFF) | (source[num2 + 2] << 16);
                 }
             }
         
             while (num3 <= num - 1)
             {
                 if (num4 == 1)
                 {
                     num2 += 4;
                     num4 = 2147483648u;
                 }
         
                 array[num3] = source[num2];
                 num3++;
                 num2++;
                 num4 >>= 1;
             }
         }
         catch
         {
             byte[] partialArray = new byte[num3];
             Array.Copy(array, partialArray, num3);
             return partialArray;
         }
     
         return array;
    }
}
