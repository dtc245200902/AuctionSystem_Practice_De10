var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

var auctionsLock = new object();
var auctions = new List<AuctionDto>
{
    new(1, "Đấu giá đồng hồ cổ Omega 1965", "Phiên bản vỏ vàng 18k nguyên bản, hoạt động chính xác.", 15_000_000m),
    new(2, "Đấu giá tranh sơn dầu Phố cổ Hà Nội", "Tác phẩm kích thước 60x80cm của họa sĩ đương đại, có chứng nhận.", 8_500_000m),
    new(3, "Đấu giá bình gốm Chu Đậu vẽ vàng", "Bình gốm thủ công men rạn cổ truyền thống, cao 45cm.", 4_200_000m)
};
var nextId = 3;

app.MapGet("/", () => Results.Ok(new
{
    service = "Auction.Api",
    status = "running"
}));

app.MapGet("/auctions", (string? keyword) =>
{
    lock (auctionsLock)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return Results.Ok(auctions.ToList());
        }

        var trimmedKeyword = keyword.Trim();
        var filtered = auctions
            .Where(a => a.Title.Contains(trimmedKeyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Results.Ok(filtered);
    }
});

app.MapGet("/auctions/{id:int}", (int id) =>
{
    lock (auctionsLock)
    {
        var auction = auctions.FirstOrDefault(x => x.Id == id);
        if (auction is null)
        {
            return Results.NotFound(new ApiError(
                "AUCTION_NOT_FOUND",
                $"Không tìm thấy phiên đấu giá có mã {id}."));
        }

        return Results.Ok(auction);
    }
});

app.MapPost("/auctions", (CreateAuctionRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title) || request.StartingPrice <= 0)
    {
        return Results.BadRequest(new ApiError(
            "INVALID_AUCTION",
            "Tiêu đề phiên đấu giá không được để trống và giá khởi điểm phải lớn hơn 0."));
    }

    AuctionDto newAuction;
    lock (auctionsLock)
    {
        nextId++;
        newAuction = new AuctionDto(
            nextId,
            request.Title.Trim(),
            request.Description?.Trim() ?? string.Empty,
            request.StartingPrice);
        auctions.Add(newAuction);
    }

    return Results.Created($"/auctions/{newAuction.Id}", newAuction);
});

app.Run();

record AuctionDto(int Id, string Title, string Description, decimal StartingPrice);

record CreateAuctionRequest(string Title, string Description, decimal StartingPrice);

record ApiError(string Code, string Message);
