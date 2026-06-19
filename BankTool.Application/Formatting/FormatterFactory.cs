using BankTool.Application.Comparison;
using BankTool.Application.Formatting;

namespace BankTool.Application.Formatting
{
    public static class FormatterFactory
    {
        public static IContentFormatter GetFormatter(
            CompareMode mode)
        {
            switch (mode)
            {
                case CompareMode.Sql:
                    return new SqlFormatter();

                case CompareMode.Json:
                    return new JsonFormatter();

                case CompareMode.Xml:
                    return new XmlFormatter();

                default:
                    return new TextFormatter();
            }
        }
    }
}

