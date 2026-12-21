using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

// Bước 4: Khởi tạo danh sách 5 phiên đấu giá mẫu trong bộ nhớ
var auctions = new List<Auction>
{
    new(1, "Đấu giá đồng hồ cổ Omega 1965", "Minh Quân", 15_000_000m, "open"),
    new(2, "Đấu giá tranh sơn dầu Phố cổ Hà Nội", "Thu Hà", 8_500_000m, "open"),
    new(3, "Đấu giá bình gốm Chu Đậu vẽ vàng", "Hoàng Nam", 4_200_000m, "closed"),
    new(4, "Đấu giá máy ảnh film Leica M3", "Đức Anh", 22_500_000m, "open"),
    new(5, "Đấu giá tượng đồng phong thủy thếp vàng", "Lan Anh", 6_800_000m, "closed")
};

// Bước 4: Endpoint GET / kiểm tra trạng thái dịch vụ
app.MapGet("/", () => Results.Ok(new
{
    service = "AuctionGraphqlApi",
    endpoint = "/graphql",
    status = "running"
}));

// Bước 9: Endpoint POST /graphql tiếp nhận và xử lý truy vấn GraphQL giản lược
app.MapPost("/graphql", (GraphqlRequest? request) =>
{
    var response = ExecuteQuery(request?.Query, auctions);
    return response.HasErrors
        ? Results.BadRequest(response)
        : Results.Ok(response);
});

app.Run();

// Bước 6: Tách danh sách tên field bên trong khối { auctions { ... } } bằng Regex
static List<string> ParseAuctionFields(string query)
{
    var normalized = Regex.Replace(query, @"\s+", " ").Trim();
    var match = Regex.Match(normalized, @"^\{\s*auctions\s*\{\s*([^{}]+?)\s*\}\s*\}$");
    if (!match.Success)
    {
        return [];
    }

    return match.Groups[1].Value
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.Ordinal)
        .ToList();
}

// Bước 7: Chọn đúng các trường được yêu cầu từ một đối tượng Auction
static Dictionary<string, object?> ShapeAuction(Auction auction, IReadOnlyList<string> fields)
{
    var shaped = new Dictionary<string, object?>(StringComparer.Ordinal);
    foreach (var field in fields)
    {
        shaped[field] = field switch
        {
            "id" => auction.Id,
            "title" => auction.Title,
            "seller" => auction.Seller,
            "startingPrice" => auction.StartingPrice,
            "status" => auction.Status,
            _ => throw new InvalidOperationException($"Trường không được hỗ trợ: {field}")
        };
    }

    return shaped;
}

// Bước 8: Kiểm tra truy vấn, xác thực field và tạo phản hồi GraphqlResponse
static GraphqlResponse ExecuteQuery(string? query, IReadOnlyList<Auction> auctions)
{
    if (string.IsNullOrWhiteSpace(query))
    {
        return GraphqlResponse.FromError("Chuỗi truy vấn 'query' không được để trống.");
    }

    var fields = ParseAuctionFields(query);
    if (fields.Count == 0)
    {
        return GraphqlResponse.FromError(
            "Không nhận diện được cấu trúc truy vấn. Định dạng hợp lệ: { auctions { id title seller startingPrice status } }.");
    }

    var allowedFields = new HashSet<string>(StringComparer.Ordinal)
    {
        "id",
        "title",
        "seller",
        "startingPrice",
        "status"
    };

    var unsupportedFields = fields.Where(f => !allowedFields.Contains(f)).ToList();
    if (unsupportedFields.Count > 0)
    {
        return GraphqlResponse.FromError(
            $"Trường không được hỗ trợ: {string.Join(", ", unsupportedFields)}. " +
            $"Các trường hợp lệ (phân biệt hoa thường): {string.Join(", ", allowedFields)}.");
    }

    var shapedAuctions = auctions
        .Select(a => ShapeAuction(a, fields))
        .ToList();

    return GraphqlResponse.FromData(new Dictionary<string, object?>
    {
        ["auctions"] = shapedAuctions
    });
}

// Bước 3: Record mô hình miền tương ứng với SDL của kiểu Auction
record Auction(int Id, string Title, string Seller, decimal StartingPrice, string Status);

// Bước 5: Kiểu request và response mô phỏng giao thức GraphQL
record GraphqlRequest(string? Query);

sealed class GraphqlResponse
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object?>? Data { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? Errors { get; init; }

    [JsonIgnore]
    public bool HasErrors => Errors is { Length: > 0 };

    public static GraphqlResponse FromData(Dictionary<string, object?> data)
        => new() { Data = data };

    public static GraphqlResponse FromError(params string[] errors)
        => new() { Errors = errors };
}
