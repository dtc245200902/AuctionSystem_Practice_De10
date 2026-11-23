using System.Text;
using Microsoft.AspNetCore.SignalR.Client;

Console.OutputEncoding = Encoding.UTF8;

const string DefaultAuctionGroup = "auction-1";

var noJoin = args.Any(a => string.Equals(a, "--no-join", StringComparison.OrdinalIgnoreCase));
var baseUrl = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(a))
    ?? "http://localhost:5200";
var hubUrl = $"{baseUrl.TrimEnd('/')}/hubs/auction";
var bidderName = noJoin ? "KhachQuanSat" : "NguoiDauGiaA";
var hasJoinedGroup = false;

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl)
    .WithAutomaticReconnect()
    .Build();

connection.On<string>("CallerResponse", message =>
{
    Console.WriteLine($"[Caller] {message}");
});

connection.On<string>("BroadcastMessage", message =>
{
    Console.WriteLine($"[Broadcast] {message}");
});

connection.On<string>("GroupMessage", message =>
{
    Console.WriteLine($"[Group] {message}");
});

connection.On<string>("SystemMessage", message =>
{
    Console.WriteLine($"[System] {message}");
});

connection.Reconnecting += error =>
{
    Console.WriteLine($"[Lifecycle] Đang kết nối lại... Lý do: {error?.Message ?? "Mất kết nối tạm thời"}");
    return Task.CompletedTask;
};

connection.Reconnected += async connectionId =>
{
    Console.WriteLine($"[Lifecycle] Đã kết nối lại thành công! ConnectionId mới: {connectionId}");
    if (hasJoinedGroup)
    {
        try
        {
            await connection.InvokeAsync("JoinAuction", DefaultAuctionGroup);
            Console.WriteLine($"[Lifecycle] Đã tự động tham gia lại nhóm '{DefaultAuctionGroup}'.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Lifecycle] Không thể tham gia lại nhóm '{DefaultAuctionGroup}': {ex.Message}");
        }
    }
};

connection.Closed += error =>
{
    Console.WriteLine($"[Lifecycle] Kết nối đã đóng. {(error is null ? "Đóng bình thường." : $"Lỗi: {error.Message}")}");
    return Task.CompletedTask;
};

Console.WriteLine($"Đang kết nối tới {hubUrl} (Bidder={bidderName}, NoJoin={noJoin})...");
await connection.StartAsync();
Console.WriteLine($"Đã kết nối thành công! ConnectionId: {connection.ConnectionId}");

await connection.InvokeAsync("VerifyBidder", bidderName);
await Task.Delay(500);

if (!noJoin)
{
    await connection.InvokeAsync("JoinAuction", DefaultAuctionGroup);
    hasJoinedGroup = true;
    await Task.Delay(500);

    await connection.InvokeAsync("SubmitLiveBid", DefaultAuctionGroup, bidderName, 1_500_000m);
    await Task.Delay(500);
}

await connection.InvokeAsync("BroadcastAuctionNotice", $"{bidderName} thông báo: Phiên đấu giá trực tuyến sắp chốt giá!");
await Task.Delay(500);

Console.WriteLine("\nClient đang lắng nghe sự kiện SignalR. Nhấn phím bất kỳ để thoát (hoặc thử tắt/bật lại server để quan sát Reconnect)...");
if (!Console.IsInputRedirected)
{
    Console.ReadKey(intercept: true);
}
else
{
    Console.ReadLine();
}

await connection.DisposeAsync();
