namespace SagaOrchestrator.Core.Models;

public class SagaContext
{
    public string OrderId { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
    public string CustomerName { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public HashSet<int> FailAtSteps { get; set; } = [];

    public bool ShouldFail(int stepIndex) => FailAtSteps.Contains(stepIndex);
}
