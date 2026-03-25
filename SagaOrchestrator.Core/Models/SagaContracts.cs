namespace SagaOrchestrator.Core.Models;

public class SagaRequest
{
    public string FromService { get; set; } = "Orchestrator";
    public string ToService { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public Dictionary<string, string> Payload { get; set; } = [];
}

public class SagaResponse
{
    public string FromService { get; set; } = string.Empty;
    public string ToService { get; set; } = "Orchestrator";
    public bool IsSuccess { get; set; }
    public string StatusCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public Dictionary<string, string> Data { get; set; } = [];
}

public class SagaStepResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public SagaRequest Request { get; set; } = new();
    public SagaResponse Response { get; set; } = new();
}
