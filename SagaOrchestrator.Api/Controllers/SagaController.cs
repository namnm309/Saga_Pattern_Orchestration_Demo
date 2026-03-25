using Microsoft.AspNetCore.Mvc;
using SagaOrchestrator.Api.Contracts;
using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;
using SagaOrchestrator.Core.Steps;

namespace SagaOrchestrator.Api.Controllers;

[ApiController]
[Route("api/saga")]
public class SagaController : ControllerBase
{
    [HttpPost("execute")]
    public async Task<IActionResult> Execute([FromBody] ExecuteSagaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName) || string.IsNullOrWhiteSpace(request.ProductName))
        {
            return BadRequest(new
            {
                success = false,
                message = "CustomerName và ProductName là bắt buộc."
            });
        }

        var context = new SagaContext
        {
            CustomerName = request.CustomerName,
            ProductName = request.ProductName,
            Quantity = request.Quantity,
            Amount = request.Amount,
            FailAtSteps = request.FailAtSteps
        };

        var steps = new List<ISagaStep>
        {
            new CreateOrderStep(),
            new ProcessPaymentStep(),
            new ReserveInventoryStep(),
            new ArrangeShippingStep()
        };

        var orchestrator = new SagaOrchestrator.Core.Core.SagaOrchestrator(steps);
        var result = await orchestrator.ExecuteSagaAsync(context);

        return Ok(new
        {
            success = true,
            message = "Saga executed.",
            data = new
            {
                orderId = context.OrderId,
                result.IsSuccess,
                result.FailedAtStep,
                result.Message,
                result.Events
            }
        });
    }
}
