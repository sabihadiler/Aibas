using System.Text.RegularExpressions;

namespace BankTool.Application.Comparison
{
    public class SqlTokenizer
    {
        public List<SqlToken> Tokenize(string sql)
        {
            sql =
                sql.Replace("\r", "");

            var matches =
                Regex.Matches(
                    sql,
                    @"[A-Za-z_][A-Za-z0-9_]*|''|:=|\|\||<>|!=|<=|>=|[=();,]|\S");

            var result =
                new List<SqlToken>();

            int index = 0;

            foreach (Match match in matches)
            {
                result.Add(new SqlToken
                {
                    Value = match.Value,
                    Index = index++
                });
            }

            return result;
        }
    }
}