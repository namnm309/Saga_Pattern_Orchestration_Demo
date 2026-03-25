using SagaOrchestrator.Core.Core;
using SagaOrchestrator.Core.Models;
using SagaOrchestrator.Core.Steps;

// ═══════════════════════════════════════════════════════════════════
//  SAGA ORCHESTRATOR PATTERN DEMO
//  Mô phỏng Order Processing: Order => Payment => Inventory => Shipping
//  Orchestrator gửi request => nhận response => quyết định next/rollback
// ═══════════════════════════════════════════════════════════════════

Console.OutputEncoding = System.Text.Encoding.UTF8;

string[] stepNames =
{
    "Create Order      (OrderService)",
    "Process Payment   (PaymentService)",
    "Reserve Inventory (InventoryService)",
    "Arrange Shipping  (ShippingService)"
};

while (true)
{
    Console.Clear();

    // Track which steps the user wants to fail
    var failSteps = new HashSet<int>();

    // ─── Header ──────────────────────────────────────────────────
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine();
    Console.WriteLine("                     ╔══════════════════════════════════════════════════════════════╗");
    Console.WriteLine("                     ║            SAGA ORCHESTRATOR PATTERN DEMO                    ║");
    Console.WriteLine("                     ║            Order Processing Flow                             ║");
    Console.WriteLine("                     ╠══════════════════════════════════════════════════════════════╣");
    Console.WriteLine("                     ║                                                              ║");
    Console.WriteLine("                     ║   Orchestrator điều phối 4 service:                          ║");
    Console.WriteLine("                     ║   Order => Payment => Inventory => Shipping                  ║");
    Console.WriteLine("                     ║                                                              ║");
    Console.WriteLine("                     ║   Mỗi step: Orchestrator gửi REQUEST => nhận RESPONSE        ║");
    Console.WriteLine("                     ║   Nếu response FAIL => Orchestrator ROLLBACK ngược lại       ║");
    Console.WriteLine("                     ║                                                              ║");
    Console.WriteLine("                     ╚══════════════════════════════════════════════════════════════╝");
    Console.ResetColor();
    Console.WriteLine();

    // ─── Interactive Toggle Menu ─────────────────────────────────
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("  Mặc định tất cả các bước đều SUCCESS.");
    Console.WriteLine("  Nếu bạn muốn bước nào FAIL, hãy nhập số (1-4). Nhập lại số đó để hủy thay đổi.");
    Console.WriteLine("  Bấm phím Enter (không nhập gì) để bắt đầu chạy.");
    Console.ResetColor();
    Console.WriteLine();

    while (true)
    {
        // Display current configuration
        for (int i = 0; i < stepNames.Length; i++)
        {
            int stepNum = i + 1;
            bool isFail = failSteps.Contains(stepNum);

            Console.Write("    ");
            if (isFail)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write($"[{stepNum}]  FAIL    ");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write($"[{stepNum}]  SUCCESS ");
            }
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"=> {stepNames[i]}");
        }
        Console.ResetColor();

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("   Nhập số bước (1-4) hoặc nhấn phím Enter để chạy: ");
        Console.ResetColor();

        var input = Console.ReadLine()?.Trim();

        // Empty input = start the saga
        if (string.IsNullOrEmpty(input))
            break;

        if (int.TryParse(input, out int toggleStep) && toggleStep >= 1 && toggleStep <= 4)
        {
            if (failSteps.Contains(toggleStep))
                failSteps.Remove(toggleStep);
            else
                failSteps.Add(toggleStep);
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("    Nhập số từ 1-4 hoặc Enter để bắt đầu!");
            Console.ResetColor();
        }

        Console.WriteLine();
    }

    Console.Clear();

    // ─── Show Selected Configuration ─────────────────────────────
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine();
    Console.WriteLine("  ╔══════════════════════════════════════════════════════════════╗");
    Console.WriteLine("  ║       CẤU HÌNH SCENARIO                                      ║");
    Console.WriteLine("  ╠══════════════════════════════════════════════════════════════╣");
    for (int i = 0; i < stepNames.Length; i++)
    {
        int stepNum = i + 1;
        bool isFail = failSteps.Contains(stepNum);
        string status = isFail ? " FAIL   " : " SUCCESS";
        string line = $"  ║  Step {stepNum}: {status} => {stepNames[i]}";
        Console.WriteLine(line.PadRight(67) + "║");
    }
    Console.WriteLine("  ╚══════════════════════════════════════════════════════════════╝");
    Console.ResetColor();

    // ─── Build Saga Steps ────────────────────────────────────────
    var steps = new List<ISagaStep>
    {
        new CreateOrderStep(),       // Step 1
        new ProcessPaymentStep(),    // Step 2
        new ReserveInventoryStep(),  // Step 3
        new ArrangeShippingStep()    // Step 4
    };

    // ─── Build Context ───────────────────────────────────────────
    var context = new SagaContext
    {
        CustomerName = "Nguyễn Văn A",
        ProductName = "Laptop Dell XPS 15",
        Quantity = 1,
        Amount = 35_000_000,
        FailAtSteps = failSteps
    };

    // ─── Execute Saga ────────────────────────────────────────────
    var orchestrator = new SagaOrchestrator.Core.Core.SagaOrchestrator(steps);
    var result = await orchestrator.ExecuteSagaAsync(context);

    Console.WriteLine();
    Console.ForegroundColor = result.IsSuccess ? ConsoleColor.Green : ConsoleColor.Red;
    Console.WriteLine(result.IsSuccess
        ? "  KẾT QUẢ: SAGA THÀNH CÔNG"
        : $"  KẾT QUẢ: SAGA THẤT BẠI TẠI STEP {result.FailedAtStep}");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("  Timeline events:");
    foreach (var e in result.Events)
    {
        Console.WriteLine($"  - Step {e.StepIndex}: {e.Kind} ({e.ServiceName})");
    }
    Console.ResetColor();

    // ─── Ask to Run Again ────────────────────────────────────────
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.Write("   Chạy lại với scenario khác? (y/n): ");
    Console.ResetColor();

    var again = Console.ReadLine();
    if (again?.Trim().ToLower() != "y")
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine();
        Console.WriteLine("  Cảm ơn đã sử dụng Saga Orchestrator Demo!");
        Console.ResetColor();
        break;
    }
}
