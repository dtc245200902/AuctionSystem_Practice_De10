using System.Net;
using System.Net.Http.Json;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

var baseUrl = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
    ? args[0].Trim()
    : "http://localhost:5100";

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseUrl)
};

Console.WriteLine($"=== Auction Console Client -> {httpClient.BaseAddress} ===");

Console.WriteLine("\n[1] GET /auctions - Lấy danh sách phiên đấu giá:");
var initialAuctions = await httpClient.GetFromJsonAsync<List<AuctionDto>>("/auctions") ?? [];
foreach (var auction in initialAuctions)
{
    Console.WriteLine($"  - #{auction.Id}: {auction.Title} | Giá khởi điểm: {auction.StartingPrice:N0} VND");
}

Console.WriteLine("\n[2] POST /auctions - Tạo mới 1 phiên đấu giá hợp lệ:");
var createRequest = new CreateAuctionRequest(
    "Đấu giá máy ảnh film Leica M3",
    "Thân máy sưu tầm sản xuất năm 1959 kèm ống kính 50mm.",
    22_500_000m);

var createResponse = await httpClient.PostAsJsonAsync("/auctions", createRequest);
Console.WriteLine($"  StatusCode: {(int)createResponse.StatusCode} {createResponse.StatusCode}");
if (createResponse.StatusCode == HttpStatusCode.Created)
{
    var createdAuction = await createResponse.Content.ReadFromJsonAsync<AuctionDto>();
    Console.WriteLine($"  Location header: {createResponse.Headers.Location}");
    if (createdAuction is not null)
    {
        Console.WriteLine($"  Đã tạo: #{createdAuction.Id} - {createdAuction.Title} ({createdAuction.StartingPrice:N0} VND)");
    }
}
else
{
    Console.WriteLine($"  Tạo thất bại: {await createResponse.Content.ReadAsStringAsync()}");
}

Console.WriteLine("\n[3] GET /auctions/1 - Lấy chi tiết phiên đấu giá số 1:");
var auction1 = await httpClient.GetFromJsonAsync<AuctionDto>("/auctions/1");
if (auction1 is not null)
{
    Console.WriteLine($"  #{auction1.Id}: {auction1.Title}");
    Console.WriteLine($"  Mô tả: {auction1.Description}");
    Console.WriteLine($"  Giá khởi điểm: {auction1.StartingPrice:N0} VND");
}

Console.WriteLine("\n[4] POST /auctions - Gửi dữ liệu không hợp lệ (tiêu đề rỗng, giá -50000):");
var invalidRequest = new CreateAuctionRequest("", "Phiên kiểm thử lỗi 400", -50_000m);
var invalidResponse = await httpClient.PostAsJsonAsync("/auctions", invalidRequest);
Console.WriteLine($"  StatusCode: {(int)invalidResponse.StatusCode} {invalidResponse.StatusCode}");
if (invalidResponse.StatusCode == HttpStatusCode.BadRequest)
{
    var error = await invalidResponse.Content.ReadFromJsonAsync<ApiError>();
    if (error is not null)
    {
        Console.WriteLine($"  ApiError -> Code: {error.Code} | Message: {error.Message}");
    }
}

record AuctionDto(int Id, string Title, string Description, decimal StartingPrice);

record CreateAuctionRequest(string Title, string Description, decimal StartingPrice);

record ApiError(string Code, string Message);
