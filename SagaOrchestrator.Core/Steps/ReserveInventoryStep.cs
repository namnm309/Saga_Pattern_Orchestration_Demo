using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Steps;

public class ReserveInventoryStep : ISagaStep
{
    public string StepName => "Reserve Inventory";
    public string ServiceName => "InventoryService";

    public Task<SagaStepResult> ExecuteAsync(SagaContext context)
    {
        var reservationId = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

        var request = new SagaRequest
        {
            FromService = "Orchestrator",
            ToService = "InventoryService",
            Action = "POST /api/inventory/reserve",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["productName"] = context.ProductName,
                ["quantity"] = context.Quantity.ToString(),
                ["warehouseId"] = "WH-HCM-01"
            }
        };

        if (context.ShouldFail(3))
        {
            var failResponse = new SagaResponse
            {
                FromService = "InventoryService",
                ToService = "Orchestrator",
                IsSuccess = false,
                StatusCode = "409 Conflict",
                Message = $"Không đủ hàng tồn kho => {context.ProductName} chỉ còn 0 sản phẩm",
                Data = new()
                {
                    ["errorCode"] = "OUT_OF_STOCK",
                    ["availableQty"] = "0",
                    ["requestedQty"] = context.Quantity.ToString()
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
            FromService = "InventoryService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = "Đã đặt trước hàng trong kho",
            Data = new()
            {
                ["reservationId"] = reservationId,
                ["productName"] = context.ProductName,
                ["quantity"] = context.Quantity.ToString(),
                ["warehouse"] = "WH-HCM-01",
                ["status"] = "RESERVED"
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
            ToService = "InventoryService",
            Action = "POST /api/inventory/release",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["productName"] = context.ProductName,
                ["quantity"] = context.Quantity.ToString(),
                ["reason"] = "Saga compensation => rollback"
            }
        };

        var response = new SagaResponse
        {
            FromService = "InventoryService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = $"Đã GIẢI PHÓNG {context.Quantity} x {context.ProductName} về kho",
            Data = new()
            {
                ["status"] = "RELEASED",
                ["availableQty"] = context.Quantity.ToString()
            }
        };

        return Task.FromResult((request, response));
    }
}
