using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;

namespace SagaOrchestrator.Core.Steps;

public class ProcessPaymentStep : ISagaStep
{
    public string StepName => "Process Payment";
    public string ServiceName => "PaymentService";

    public Task<SagaStepResult> ExecuteAsync(SagaContext context)
    {
        var transactionId = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

        var request = new SagaRequest
        {
            FromService = "Orchestrator",
            ToService = "PaymentService",
            Action = "POST /api/payments/charge",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["amount"] = $"{context.Amount:N0} VNĐ",
                ["currency"] = "VND",
                ["paymentMethod"] = "CREDIT_CARD",
                ["customerName"] = context.CustomerName
            }
        };

        if (context.ShouldFail(2))
        {
            var failResponse = new SagaResponse
            {
                FromService = "PaymentService",
                ToService = "Orchestrator",
                IsSuccess = false,
                StatusCode = "402 Payment Required",
                Message = "Số dư không đủ hoặc thẻ bị từ chối",
                Data = new()
                {
                    ["errorCode"] = "INSUFFICIENT_FUNDS",
                    ["cardLast4"] = "****4242"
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
            FromService = "PaymentService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = "Thanh toán thành công",
            Data = new()
            {
                ["transactionId"] = transactionId,
                ["amount"] = $"{context.Amount:N0} VNĐ",
                ["status"] = "CHARGED",
                ["chargedAt"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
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
            ToService = "PaymentService",
            Action = "POST /api/payments/refund",
            Payload = new()
            {
                ["orderId"] = context.OrderId,
                ["amount"] = $"{context.Amount:N0} VNĐ",
                ["reason"] = "Saga compensation => rollback"
            }
        };

        var response = new SagaResponse
        {
            FromService = "PaymentService",
            ToService = "Orchestrator",
            IsSuccess = true,
            StatusCode = "200 OK",
            Message = $"Đã HOÀN TIỀN {context.Amount:N0} VNĐ",
            Data = new()
            {
                ["refundId"] = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
                ["status"] = "REFUNDED"
            }
        };

        return Task.FromResult((request, response));
    }
}
