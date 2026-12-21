using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;

var baseUrl = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0])
    ? args[0].Trim().TrimEnd('/')
    : "http://localhost:5200";

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseUrl)
};

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

Console.WriteLine($"=== AuctionGraphqlClient -> {baseUrl}/graphql ===");

// Bước 11: Ba truy vấn có chủ đích
const string queryA = "{ auctions { id title } }";
const string queryB = "{ auctions { id title seller startingPrice status } }";
const string queryC = "{ auctions { id title buyNowPrice } }";

await SendQueryAsync(httpClient, "Truy vấn A (Chỉ chọn 2 trường: id, title)", queryA, jsonOptions);
await SendQueryAsync(httpClient, "Truy vấn B (Đủ cả 5 trường)", queryB, jsonOptions);
await SendQueryAsync(httpClient, "Truy vấn C (Cố tình yêu cầu trường không hỗ trợ: buyNowPrice)", queryC, jsonOptions);

// Bước 10: Gửi POST /graphql và hiển thị Data hoặc Errors
static async Task SendQueryAsync(HttpClient client, string title, string query, JsonSerializerOptions jsonOptions)
{
    Console.WriteLine($"\n--- {title} ---");
    Console.WriteLine($"Query: {query}");

    try
    {
        var response = await client.PostAsJsonAsync("/graphql", new GraphqlRequest(query));
        Console.WriteLine($"HTTP Status: {(int)response.StatusCode} {response.StatusCode}");

        var payload = await response.Content.ReadFromJsonAsync<GraphqlClientResponse>();
        if (payload is null)
        {
            Console.WriteLine("Phản hồi rỗng từ server.");
            return;
        }

        if (!response.IsSuccessStatusCode || payload.Errors is { Length: > 0 })
        {
            Console.WriteLine("Errors:");
            foreach (var error in payload.Errors ?? [])
            {
                Console.WriteLine($"  - {error}");
            }
            return;
        }

        if (payload.Data.HasValue)
        {
            var formatted = JsonSerializer.Serialize(payload.Data.Value, jsonOptions);
            Console.WriteLine($"Data:\n{formatted}");
        }
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"[Lỗi kết nối] Không thể kết nối tới server ({client.BaseAddress}): {ex.Message}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Lỗi xử lý] {ex.Message}");
    }
}

record GraphqlRequest(string Query);

record GraphqlClientResponse(JsonElement? Data, string[]? Errors);
