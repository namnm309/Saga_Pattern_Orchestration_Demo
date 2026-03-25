using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Steps;

public class ArrangeShippingStep : ISagaStep
{
    public string StepName => "Arrange Shipping";
    public string ServiceName => "ShippingService";

    public Task<SagaStepResult> ExecuteAsync(SagaContext context)
    {
        var shipmentId = "SHIP-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();

        var request = new SagaRequest
        {
            FromService = "Orchestrator",
            ToService = "ShippingService",
            Action = "POST /api/shipping/arrange",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["customerName"] = context.CustomerName,
                ["productName"] = context.ProductName,
                ["quantity"] = context.Quantity.ToString(),
                ["shippingMethod"] = "EXPRESS",
                ["address"] = "123 Nguyễn Huệ, Q1, TP.HCM"
            }
        };

        if (context.ShouldFail(4))
        {
            var failResponse = new SagaResponse
            {
                FromService = "ShippingService",
                ToService = "Orchestrator",
                IsSuccess = false,
                StatusCode = "503 Service Unavailable",
                Message = "Không có shipper khả dụng trong khu vực giao hàng",
                Data = new()
                {
                    ["errorCode"] = "NO_DRIVER_AVAILABLE",
                    ["region"] = "HCM-Q1"
                }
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
            FromService = "ShippingService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = "Đã sắp xếp vận chuyển",
            Data = new()
            {
                ["shipmentId"] = shipmentId,
                ["estimatedDelivery"] = DateTime.Now.AddDays(3).ToString("yyyy-MM-dd"),
                ["carrier"] = "GHN Express",
                ["status"] = "ARRANGED"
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
            ToService = "ShippingService",
            Action = "POST /api/shipping/cancel",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["reason"] = "Saga compensation => rollback"
            }
        };

        var response = new SagaResponse
        {
            FromService = "ShippingService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = $"Đã HỦY vận chuyển đơn #{context.OrderId}",
            Data = new()
            {
                ["status"] = "CANCELLED"
            }
        };

        return Task.FromResult((request, response));
    }
}
