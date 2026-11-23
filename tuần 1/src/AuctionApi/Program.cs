var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<BidSequenceService>();

var app = builder.Build();

app.MapGet("/", () => Results.Ok(new
{
    service = "AuctionApi",
    status = "running"
}));

app.MapGet("/auctions/{title}", (string title, string? status) =>
{
    var trimmedTitle = title.Trim();
    var isClosed = string.Equals(status?.Trim(), "closed", StringComparison.OrdinalIgnoreCase);
    var normalizedStatus = isClosed ? "closed" : "open";

    var message = isClosed
        ? $"Phiên đấu giá '{trimmedTitle}' đã kết thúc."
        : $"Phiên đấu giá '{trimmedTitle}' hiện đang mở, mời bạn tham gia đặt giá.";

    return Results.Ok(new AuctionStatusResponse(trimmedTitle, normalizedStatus, message));
});

app.MapPost("/bids", (PlaceBidRequest request, BidSequenceService sequenceService) =>
{
    if (string.IsNullOrWhiteSpace(request.BidderName) || request.Amount <= 0)
    {
        return Results.BadRequest(new ApiError(
            "INVALID_BID",
            "Tên người đặt giá không được để trống và số tiền đặt giá phải lớn hơn 0."));
    }

    var bid = sequenceService.CreateBid(request.BidderName.Trim(), request.Amount);
    return Results.Created($"/bids/{bid.BidId}", bid);
});

app.Run();

sealed class BidSequenceService
{
    private int _lastBidId;

    public BidResponse CreateBid(string bidderName, decimal amount)
    {
        var nextId = Interlocked.Increment(ref _lastBidId);
        return new BidResponse(nextId, bidderName, amount, DateTime.UtcNow);
    }
}

record PlaceBidRequest(string BidderName, decimal Amount);

record BidResponse(int BidId, string BidderName, decimal Amount, DateTime CreatedAtUtc);

record AuctionStatusResponse(string AuctionTitle, string Status, string Message);

record ApiError(string Code, string Message);
