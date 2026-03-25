namespace SagaOrchestrator.Api.Contracts;

public class ExecuteSagaRequest
{
    public string CustomerName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public HashSet<int> FailAtSteps { get; set; } = [];
}
