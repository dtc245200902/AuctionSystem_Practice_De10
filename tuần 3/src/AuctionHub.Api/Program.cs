using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "AuctionHub.Api",
    status = "running"
}));

app.MapHub<AuctionHub>("/hubs/auction");

app.Run();

sealed class AuctionHub : Hub
{
    public Task VerifyBidder(string bidderName)
    {
        var shortId = GetShortConnectionId();
        var message = $"Tài khoản '{bidderName}' (kết nối {shortId}) đã xác thực hợp lệ và sẵn sàng tham gia đấu giá.";
        return Clients.Caller.SendAsync("CallerResponse", message);
    }

    public Task BroadcastAuctionNotice(string message)
    {
        var payload = $"[Thông báo toàn sàn] {message}";
        return Clients.All.SendAsync("BroadcastMessage", payload);
    }

    public async Task JoinAuction(string auctionGroup)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, auctionGroup);
        var shortId = GetShortConnectionId();
        await Clients.Group(auctionGroup).SendAsync(
            "GroupMessage",
            $"[{auctionGroup}] Bidder {shortId} vừa tham gia theo dõi phiên đấu giá.");
    }

    public Task SubmitLiveBid(string auctionGroup, string bidderName, decimal amount)
    {
        var payload = $"[{auctionGroup}] {bidderName} vừa đặt mức giá mới: {amount:N0} VND.";
        return Clients.Group(auctionGroup).SendAsync("GroupMessage", payload);
    }

    public override async Task OnConnectedAsync()
    {
        var shortId = GetShortConnectionId();
        await Clients.All.SendAsync("SystemMessage", $"Kết nối mới {shortId} đã tham gia hệ thống đấu giá.");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var shortId = GetShortConnectionId();
        var reason = exception is null ? "ngắt kết nối chủ động" : "mất kết nối đột ngột";
        await Clients.All.SendAsync("SystemMessage", $"Kết nối {shortId} đã rời hệ thống ({reason}).");
        await base.OnDisconnectedAsync(exception);
    }

    private string GetShortConnectionId()
        => Context.ConnectionId.Length >= 6 ? Context.ConnectionId[..6] : Context.ConnectionId;
}
