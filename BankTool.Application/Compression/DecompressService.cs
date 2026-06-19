using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using BankTool.Application.Formatting;

namespace BankTool.Application.Compression
{
    public class DecompressService
    {
        public string Decompress(string compressedText)
        {
            if (string.IsNullOrWhiteSpace(compressedText))
                return string.Empty;

            // Strip all whitespaces and newlines
            string cleaned = System.Text.RegularExpressions.Regex.Replace(compressedText, @"\s+", "");

            // Fix padding by removing existing padding first to avoid duplicate padding chars
            cleaned = cleaned.TrimEnd('=');
            int mod = cleaned.Length % 4;
            if (mod > 0)
            {
                cleaned += new string('=', 4 - mod);
            }

            // Perform regex check to verify if the string only contains valid base64 alphabet characters
            if (!System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^[a-zA-Z0-9\+/]*={0,2}$"))
            {
                // If not valid Base64, return the text directly
                return FormatClean(compressedText);
            }

            byte[] compressedBytes;
            try
            {
                compressedBytes = Convert.FromBase64String(cleaned);
            }
            catch
            {
                // If not valid Base64, return the text directly
                return FormatClean(compressedText);
            }

            // 1. Try Method 1: DeflateStream decompress (from compressed bytes)
            try
            {
                using (var decompressedStream = new MemoryStream())
                {
                    using (var compressedStream = new MemoryStream(compressedBytes))
                    {
                        using (var decompressorStream = new DeflateStream(compressedStream, CompressionMode.Decompress))
                        {
                            decompressorStream.CopyTo(decompressedStream);
                        }
                        string decompressedText = Encoding.UTF8.GetString(decompressedStream.ToArray());
                        if (!string.IsNullOrEmpty(decompressedText))
                        {
                            return FormatClean(decompressedText);
                        }
                    }
                }
            }
            catch
            {
                // Fall through to next format
            }

            // 2. Try Method 2: Custom LZSS decompress (Banka yerel decompress algoritması)
            try
            {
                byte[] decompressedBytes = Decompress(compressedBytes);

                // Try to parse WCF Binary XML
                try
                {
                    using (var ms = new MemoryStream(decompressedBytes))
                    {
                        using (var reader = XmlDictionaryReader.CreateBinaryReader(ms, XmlDictionaryReaderQuotas.Max))
                        {
                            var doc = new XmlDocument();
                            doc.Load(reader);
                            using (var sw = new StringWriter())
                            {
                                using (var writer = new XmlTextWriter(sw))
                                {
                                    writer.Formatting = System.Xml.Formatting.Indented;
                                    doc.WriteTo(writer);
                                    string cleanXml = sw.ToString();
                                    return FormatClean(cleanXml);
                                }
                            }
                        }
                    }
                }
                catch
                {
                    // Fallback to plain UTF-8 string if it is not WCF Binary XML
                    string decompressedText = Encoding.UTF8.GetString(decompressedBytes);
                    return FormatClean(decompressedText);
                }
            }
            catch
            {
                // Fallback: return as-is
                try
                {
                    return FormatClean(Encoding.UTF8.GetString(compressedBytes));
                }
                catch
                {
                    return FormatClean(compressedText);
                }
            }
        }

        public string FormatClean(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            string cleaned = CleanControlCharacters(input);

            string trimmed = cleaned.Trim();
            if (trimmed.StartsWith("{") || trimmed.StartsWith("["))
            {
                var jsonFormatter = new JsonFormatter();
                return jsonFormatter.Format(cleaned);
            }
            else if (trimmed.StartsWith("<"))
            {
                var xmlFormatter = new XmlFormatter();
                string formatted = xmlFormatter.Format(cleaned);
                if (formatted == cleaned && IsHtml(trimmed))
                {
                    var htmlFormatter = new HtmlFormatter();
                    return htmlFormatter.Format(cleaned);
                }
                return formatted;
            }

            return cleaned;
        }

        private bool IsHtml(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string trimmed = text.Trim();
            
            if (!trimmed.StartsWith("<")) return false;
            
            string lower = trimmed.ToLowerInvariant();
            if (lower.StartsWith("<!doctype html") ||
                lower.Contains("<html") ||
                lower.Contains("<body") ||
                lower.Contains("<meta") ||
                lower.Contains("<table") ||
                lower.Contains("<div") ||
                lower.Contains("<br") ||
                lower.Contains("<span") ||
                lower.Contains("<p ") ||
                lower.Contains("<p>"))
            {
                return true;
            }
            
            return false;
        }

        private string CleanControlCharacters(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;

            StringBuilder sb = new StringBuilder(input.Length);
            foreach (char c in input)
            {
                // Keep all printable characters, extended ASCII, Turkish characters, quotes, and standard whitespace control characters (LF, CR, Tab).
                if (c == '\n' || c == '\r' || c == '\t' || c >= 32)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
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

        public byte[] Decompress(byte[] source)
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
                 try
                 {
                     Array.Copy(source, headerLen(source), array4, 0, num);
                 }
                 catch
                 {
                     // Return empty or truncated copy if source is smaller
                     int copyLen = Math.Min(num, source.Length - headerLen(source));
                     if (copyLen > 0)
                     {
                         byte[] truncated = new byte[copyLen];
                         Array.Copy(source, headerLen(source), truncated, 0, copyLen);
                         return truncated;
                     }
                     return new byte[0];
                 }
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
}