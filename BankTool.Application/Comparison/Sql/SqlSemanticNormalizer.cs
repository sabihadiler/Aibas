using System.Text;
using System.Text.RegularExpressions;

namespace BankTool.Application.Comparison.Sql
{
    public static class SqlSemanticNormalizer
    {
        public static List<string> Normalize(
            string sql)
        {
            var result =
                new List<string>();

            sql =
                sql.Replace("\r", "");

            var lines =
                sql.Split('\n');

            var current =
                new StringBuilder();

            foreach (var raw in lines)
            {
                var line =
                    raw.Trim();

                // SKIP EMPTY
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                // NORMALIZE SPACES
                line =
                    Regex.Replace(
                        line,
                        @"\s+",
                        " ");

                // APPEND
                current.AppendLine(line);

                bool shouldSplit =

                    // SQL END
                    line.EndsWith(";")

                    ||

                    // ASSIGNMENT
                    line.Contains(":=")

                    ||

                    // UNION
                    line.Contains("UNION")

                    ||

                    // WHERE
                    line.StartsWith("WHERE")

                    ||

                    // AND
                    line.StartsWith("AND ")

                    ||

                    // OR
                    line.StartsWith("OR ")

                    ||

                    // IF
                    line.StartsWith("IF ")

                    ||

                    // ELSE
                    line == "ELSE"

                    ||

                    // END IF
                    line.StartsWith("END IF");

                if (shouldSplit)
                {
                    result.Add(
                        current
                            .ToString()
                            .Trim());

                    current.Clear();
                }
            }

            // LAST BLOCK
            if (current.Length > 0)
            {
                result.Add(
                    current
                        .ToString()
                        .Trim());
            }

            return result;
        }
    }
}