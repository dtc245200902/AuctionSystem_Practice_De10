using System.Text;
using AuctionGrpc;
using Grpc.Core;
using Grpc.Net.Client;

Console.OutputEncoding = Encoding.UTF8;

var serverUrl = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
    ? args[0].Trim()
    : "http://localhost:5200";

Console.WriteLine($"=== AuctionGrpcClient -> {serverUrl} ===");

// Bước 8: Tái sử dụng một GrpcChannel cho toàn bộ lời gọi unary RPC qua HTTP/2
using var channel = GrpcChannel.ForAddress(serverUrl);
var client = new AuctionCalculator.AuctionCalculatorClient(channel);

// Bước 9: Gọi đủ 4 phép tính unary RPC
Console.WriteLine("\n[1] Bốn phép tính nghiệp vụ đấu giá (Unary RPC):");
await TryCallAsync("AddBidStep (1,500,000 + 250,000)", async () =>
{
    var reply = await client.AddBidStepAsync(new CalcRequest { A = 1_500_000, B = 250_000 });
    return $"Kết quả = {reply.Result:N0}";
});

await TryCallAsync("SubtractDeposit (2,000,000 - 300,000)", async () =>
{
    var reply = await client.SubtractDepositAsync(new CalcRequest { A = 2_000_000, B = 300_000 });
    return $"Kết quả = {reply.Result:N0}";
});

await TryCallAsync("MultiplyLotTotal (500,000 * 7)", async () =>
{
    var reply = await client.MultiplyLotTotalAsync(new CalcRequest { A = 500_000, B = 7 });
    return $"Kết quả = {reply.Result:N0}";
});

await TryCallAsync("DivideSplitShare (1,000,000 / 4)", async () =>
{
    var reply = await client.DivideSplitShareAsync(new CalcRequest { A = 1_000_000, B = 4 });
    return $"Kết quả = {reply.Result:N0}";
});

// Bước 10: Chia cho 0 (InvalidArgument) và thử lại với mẫu số khác 0
Console.WriteLine("\n[2] Kiểm thử chia cho 0 (InvalidArgument) và gọi lại hợp lệ:");
await TryCallAsync("DivideSplitShare (1,000,000 / 0)", async () =>
{
    var reply = await client.DivideSplitShareAsync(new CalcRequest { A = 1_000_000, B = 0 });
    return $"Kết quả = {reply.Result:N0}";
});

await TryCallAsync("DivideSplitShare (1,000,000 / 5) - thử lại hợp lệ", async () =>
{
    var reply = await client.DivideSplitShareAsync(new CalcRequest { A = 1_000_000, B = 5 });
    return $"Kết quả = {reply.Result:N0}";
});

// Bước 11: Thử deadline đã hết hạn trong quá khứ (DeadlineExceeded)
Console.WriteLine("\n[3] Kiểm thử Deadline đã hết hạn (DeadlineExceeded):");
await TryCallAsync("AddBidStep với deadline = UtcNow - 1s", async () =>
{
    var reply = await client.AddBidStepAsync(
        new CalcRequest { A = 1_000_000, B = 100_000 },
        deadline: DateTime.UtcNow.AddSeconds(-1));
    return $"Kết quả = {reply.Result:N0}";
});

// Bước 12: Thử CancellationToken đã bị hủy trước khi gửi (Cancelled)
Console.WriteLine("\n[4] Kiểm thử CancellationToken đã hủy trước khi gửi (Cancelled):");
using var cts = new CancellationTokenSource();
cts.Cancel();

await TryCallAsync("AddBidStep với CancellationToken đã Cancel()", async () =>
{
    var reply = await client.AddBidStepAsync(
        new CalcRequest { A = 1_000_000, B = 100_000 },
        cancellationToken: cts.Token);
    return $"Kết quả = {reply.Result:N0}";
});

static async Task TryCallAsync(string label, Func<Task<string>> action)
{
    try
    {
        var resultText = await action();
        Console.WriteLine($"  [OK] {label} -> {resultText}");
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"  [RpcException] {label} -> StatusCode={ex.StatusCode} | Detail=\"{ex.Status.Detail}\"");
    }
}
