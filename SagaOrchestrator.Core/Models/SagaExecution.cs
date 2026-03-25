namespace SagaOrchestrator.Core.Models;

public enum SagaEventKind
{
    ExecuteRequest,
    ExecuteResponse,
    CompensateRequest,
    CompensateResponse
}

public class SagaExecutionEvent
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public int StepIndex { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public SagaEventKind Kind { get; set; }
    public SagaRequest? Request { get; set; }
    public SagaResponse? Response { get; set; }
}

public class SagaExecutionResult
{
    public bool IsSuccess { get; set; }
    public int? FailedAtStep { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<SagaExecutionEvent> Events { get; set; } = [];
}
