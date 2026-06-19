namespace BankTool.Domain
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T Data { get; set; }
        public string Error { get; set; }
        public string CorrelationId { get; set; }
    }
}