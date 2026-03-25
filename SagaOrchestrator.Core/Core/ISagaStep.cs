using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Core;

public interface ISagaStep
{
    string StepName { get; }
    string ServiceName { get; }
    Task<SagaStepResult> ExecuteAsync(SagaContext context);
    Task<(SagaRequest Request, SagaResponse Response)> CompensateAsync(SagaContext context);
}
