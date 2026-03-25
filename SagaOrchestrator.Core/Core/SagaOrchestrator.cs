using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Core;

public class SagaOrchestrator
{
    private readonly IReadOnlyList<ISagaStep> _steps;

    public SagaOrchestrator(IReadOnlyList<ISagaStep> steps)
    {
        _steps = steps;
    }

    public async Task<SagaExecutionResult> ExecuteSagaAsync(SagaContext context)
    {
        var completedSteps = new Stack<(int Index, ISagaStep Step)>();
        var events = new List<SagaExecutionEvent>();

        for (var i = 0; i < _steps.Count; i++)
        {
            var stepIndex = i + 1;
            var step = _steps[i];
            var result = await step.ExecuteAsync(context);

            events.Add(new SagaExecutionEvent
            {
                StepIndex = stepIndex,
                StepName = step.StepName,
                ServiceName = step.ServiceName,
                Kind = SagaEventKind.ExecuteRequest,
                Request = result.Request
            });

            events.Add(new SagaExecutionEvent
            {
                StepIndex = stepIndex,
                StepName = step.StepName,
                ServiceName = step.ServiceName,
                Kind = SagaEventKind.ExecuteResponse,
                Response = result.Response
            });

            if (result.IsSuccess)
            {
                completedSteps.Push((stepIndex, step));
                continue;
            }

            await CompensateAsync(completedSteps, context, events);
            return new SagaExecutionResult
            {
                IsSuccess = false,
                FailedAtStep = stepIndex,
                Message = result.Message,
                Events = events
            };
        }

        return new SagaExecutionResult
        {
            IsSuccess = true,
            Message = "Saga completed successfully.",
            Events = events
        };
    }

    private static async Task CompensateAsync(
        Stack<(int Index, ISagaStep Step)> completedSteps,
        SagaContext context,
        ICollection<SagaExecutionEvent> events)
    {
        while (completedSteps.Count > 0)
        {
            var (stepIndex, step) = completedSteps.Pop();
            var (request, response) = await step.CompensateAsync(context);

            events.Add(new SagaExecutionEvent
            {
                StepIndex = stepIndex,
                StepName = step.StepName,
                ServiceName = step.ServiceName,
                Kind = SagaEventKind.CompensateRequest,
                Request = request
            });

            events.Add(new SagaExecutionEvent
            {
                StepIndex = stepIndex,
                StepName = step.StepName,
                ServiceName = step.ServiceName,
                Kind = SagaEventKind.CompensateResponse,
                Response = response
            });
        }
    }
}
