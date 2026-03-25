"use client";

import { useMemo, useState } from "react";

type SagaEvent = {
  timestamp: string;
  stepIndex: number;
  stepName: string;
  serviceName: string;
  kind: "ExecuteRequest" | "ExecuteResponse" | "CompensateRequest" | "CompensateResponse";
  request?: {
    fromService?: string;
    toService?: string;
    action?: string;
    payload?: Record<string, string>;
  };
  response?: {
    fromService?: string;
    toService?: string;
    isSuccess?: boolean;
    statusCode?: string;
    message?: string;
    data?: Record<string, string>;
  };
};

type SagaResult = {
  orderId: string;
  isSuccess: boolean;
  failedAtStep: number | null;
  message: string;
  events: SagaEvent[];
};

const apiBaseUrl = process.env.NEXT_PUBLIC_API_BASE_URL ?? "http://localhost:5066";

export default function Home() {
  const [customerName, setCustomerName] = useState("Nguyễn Văn A");
  const [productName, setProductName] = useState("Laptop Dell XPS 15");
  const [quantity, setQuantity] = useState(1);
  const [amount, setAmount] = useState(35000000);
  const [failAtSteps, setFailAtSteps] = useState<number[]>([]);
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<SagaResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  const stepLabels = useMemo(
    () => [
      "Step 1 - Create Order",
      "Step 2 - Process Payment",
      "Step 3 - Reserve Inventory",
      "Step 4 - Arrange Shipping",
    ],
    []
  );

  const toggleStep = (step: number) => {
    setFailAtSteps((prev) =>
      prev.includes(step) ? prev.filter((s) => s !== step) : [...prev, step].sort((a, b) => a - b)
    );
  };

  const runSaga = async () => {
    setLoading(true);
    setError(null);
    setResult(null);
    try {
      const response = await fetch(`${apiBaseUrl}/api/saga/execute`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ customerName, productName, quantity, amount, failAtSteps }),
      });
      const payload = await response.json();
      if (!response.ok || !payload?.success) {
        throw new Error(payload?.message ?? "Saga API failed.");
      }
      setResult(payload.data as SagaResult);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Lỗi không xác định.");
    } finally {
      setLoading(false);
    }
  };

  const toPrettyJson = (value: unknown) => JSON.stringify(value, null, 2);

  const getDecisionText = (event: SagaEvent) => {
    if (event.kind === "ExecuteResponse") {
      if (event.response?.isSuccess) {
        return `Orchestrator nhận response SUCCESS từ ${event.serviceName} -> tiếp tục step kế tiếp`;
      }
      return `Orchestrator nhận response FAIL từ ${event.serviceName} -> kích hoạt rollback`;
    }

    if (event.kind === "CompensateResponse") {
      return `Orchestrator xác nhận compensate thành công cho ${event.stepName}`;
    }

    if (event.kind === "ExecuteRequest") {
      return `Orchestrator gửi request thực thi sang ${event.serviceName}`;
    }

    return `Orchestrator gửi request hoàn tác sang ${event.serviceName}`;
  };

  return (
    <main style={{ maxWidth: 980, margin: "0 auto", padding: 24, display: "grid", gap: 16 }}>
      <h1>Saga Orchestrator Demo (Next.js + .NET API)</h1>

      <section style={{ border: "1px solid #333", borderRadius: 12, padding: 16, display: "grid", gap: 12 }}>
        <h2>Cấu hình đơn hàng</h2>
        <input value={customerName} onChange={(e) => setCustomerName(e.target.value)} placeholder="Customer name" />
        <input value={productName} onChange={(e) => setProductName(e.target.value)} placeholder="Product name" />
        <input type="number" value={quantity} onChange={(e) => setQuantity(Number(e.target.value))} min={1} />
        <input type="number" value={amount} onChange={(e) => setAmount(Number(e.target.value))} min={0} />
      </section>

      <section style={{ border: "1px solid #333", borderRadius: 12, padding: 16, display: "grid", gap: 8 }}>
        <h2>Chọn step mô phỏng FAIL</h2>
        {stepLabels.map((label, idx) => {
          const step = idx + 1;
          return (
            <label key={step} style={{ display: "flex", gap: 8 }}>
              <input type="checkbox" checked={failAtSteps.includes(step)} onChange={() => toggleStep(step)} />
              {label}
            </label>
          );
        })}
      </section>

      <button onClick={runSaga} disabled={loading} style={{ padding: "10px 16px", width: 220 }}>
        {loading ? "Đang chạy..." : "Chạy Saga"}
      </button>

      {error && <p style={{ color: "crimson" }}>{error}</p>}

      {result && (
        <section style={{ border: "1px solid #333", borderRadius: 12, padding: 16, display: "grid", gap: 10 }}>
          <h2>Kết quả</h2>
          <p>Order ID: {result.orderId}</p>
          <p>Trạng thái: {result.isSuccess ? "THÀNH CÔNG" : `THẤT BẠI (step ${result.failedAtStep})`}</p>
          <p>Message: {result.message}</p>
          <h3>Timeline chi tiết</h3>
          <div style={{ display: "grid", gap: 10 }}>
            {result.events.map((event, index) => (
              <details
                key={`${event.kind}-${event.stepIndex}-${index}`}
                style={{
                  border: "1px solid #444",
                  borderRadius: 10,
                  padding: 10,
                  background: "transparent",
                }}
              >
                <summary style={{ cursor: "pointer", fontWeight: 600 }}>
                  Step {event.stepIndex} - {event.stepName} - {event.kind} ({event.serviceName})
                  {event.response?.statusCode ? ` - ${event.response.statusCode}` : ""}
                </summary>

                <div style={{ marginTop: 10, display: "grid", gap: 8 }}>
                  <p style={{ margin: 0, color: "crimson" }}>
                    <strong>Orchestrator flow:</strong> {getDecisionText(event)}
                  </p>

                  <div>
                    <p style={{ marginBottom: 6 }}>
                      <strong>Request</strong>
                    </p>
                    {event.request ? (
                      <pre
                        style={{
                          margin: 0,
                          padding: 10,
                          borderRadius: 8,
                          border: "1px solid #555",
                          overflowX: "auto",
                          background: "transparent",
                        }}
                      >
                        {toPrettyJson(event.request)}
                      </pre>
                    ) : (
                      <p style={{ margin: 0, color: "#aaa" }}>Không có request trong event này.</p>
                    )}
                  </div>

                  <div>
                    <p style={{ marginBottom: 6 }}>
                      <strong>Response</strong>
                    </p>
                    {event.response ? (
                      <pre
                        style={{
                          margin: 0,
                          padding: 10,
                          borderRadius: 8,
                          border: "1px solid #555",
                          overflowX: "auto",
                          background: "transparent",
                        }}
                      >
                        {toPrettyJson(event.response)}
                      </pre>
                    ) : (
                      <p style={{ margin: 0, color: "#aaa" }}>Không có response trong event này.</p>
                    )}
                  </div>
                </div>
              </details>
            ))}
          </div>
        </section>
      )}
    </main>
  );
}
