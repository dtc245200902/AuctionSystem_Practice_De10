using AuctionGrpcService.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình HTTP/2 không mã hóa (h2c) để chạy gRPC trên http://localhost:5200
builder.WebHost.ConfigureKestrel(options =>
{
    options.ConfigureEndpointDefaults(listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

// Bước 7: Đăng ký dịch vụ gRPC
builder.Services.AddGrpc();

var app = builder.Build();

// Bước 7: Ánh xạ gRPC service và endpoint kiểm tra HTTP GET /
app.MapGrpcService<AuctionCalculatorService>();
app.MapGet("/", () => Results.Ok(new
{
    service = "AuctionGrpcService",
    protocol = "gRPC (HTTP/2 h2c)",
    status = "running"
}));

app.Run();
