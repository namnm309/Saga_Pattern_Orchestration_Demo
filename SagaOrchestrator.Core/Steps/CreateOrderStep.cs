using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Steps;

public class CreateOrderStep : ISagaStep
{
    public string StepName => "Create Order";
    public string ServiceName => "OrderService";

    public Task<SagaStepResult> ExecuteAsync(SagaContext context)
    {
        var request = new SagaRequest
        {
            FromService = "Orchestrator",
            ToService = "OrderService",
            Action = "POST /api/orders",
            Payload = new()
            {
                ["customerId"] = context.CustomerName,
                ["productName"] = context.ProductName,
                ["quantity"] = context.Quantity.ToString(),
                ["totalAmount"] = $"{context.Amount:N0} VNĐ"
            }
        };

        if (context.ShouldFail(1))
        {
            var failResponse = new SagaResponse
            {
                FromService = "OrderService",
                ToService = "Orchestrator",
                IsSuccess = false,
                StatusCode = "500 Internal Server Error",
                Message = "Database connection timeout => không thể tạo đơn hàng",
                Data = new() { ["error"] = "SqlTimeoutException" }
            };
            return Task.FromResult(new SagaStepResult
            {
                IsSuccess = false,
                Message = failResponse.Message,
                Request = request,
                Response = failResponse
            });
        }

        var response = new SagaResponse
        {
            FromService = "OrderService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "201 Created",
            Message = "Đơn hàng đã được tạo thành công",
            Data = new()
            {
                ["orderId"] = context.OrderId,
                ["status"] = "CREATED",
                ["createdAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            }
        };

        return Task.FromResult(new SagaStepResult
        {
            IsSuccess = true,
            Message = response.Message,
            Request = request,
            Response = response
        });
    }

    public Task<(SagaRequest Request, SagaResponse Response)> CompensateAsync(SagaContext context)
    {
        var request = new SagaRequest
        {
            FromService = "Orchestrator",
            ToService = "OrderService",
            Action = "DELETE /api/orders/{orderId}",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["reason"] = "Saga compensation => rollback"
            }
        };

        var response = new SagaResponse
        {
            FromService = "OrderService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = $"Đơn hàng #{context.OrderId} đã bị HỦY",
            Data = new()
            {
                ["orderId"] = context.OrderId,
                ["status"] = "CANCELLED"
            }
        };

        return Task.FromResult((request, response));
    }
}
