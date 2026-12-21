# Đề tài 10: Hệ thống Đấu giá Trực tuyến (.NET 10)


---

## 1. Cấu trúc thư mục

```text
AuctionSystem_Practice/
├── tuần 1/
│   ├── AuctionApi.slnx
│   └── src/
│       └── AuctionApi/
│           └── Program.cs
├── tuần 2/
│   ├── AuctionRest.slnx
│   └── src/
│       ├── Auction.Api/
│       │   └── Program.cs
│       └── Auction.Client/
│           └── Program.cs
├── tuần 3/
│   ├── AuctionSignalR.slnx
│   └── src/
│       ├── AuctionHub.Api/
│       │   └── Program.cs
│       └── Bidder.Client/
│           └── Program.cs
├── tuần 4/
│   ├── AuctionGraphql.slnx
│   └── src/
│       ├── AuctionGraphqlApi/
│       │   └── Program.cs
│       └── AuctionGraphqlClient/
│           └── Program.cs
├── tuần 5/
│   ├── AuctionGrpc.slnx
│   └── src/
│       ├── AuctionGrpcService/
│       │   ├── Protos/
│       │   │   └── auction_calc.proto
│       │   ├── Services/
│       │   │   └── AuctionCalculatorService.cs
│       │   └── Program.cs
│       └── AuctionGrpcClient/
│           └── Program.cs
└── tuần 6/
    ├── AuctionMessaging.slnx
    └── src/
        ├── AuctionMessaging.Contracts/
        │   └── Messages.cs
        ├── AuctionTaskSender/
        │   └── Program.cs
        └── AuctionTaskWorker/
            └── Program.cs
```

---

## 2. Yêu cầu môi trường & Build

- **.NET SDK:** `10.0` (`net10.0`)
- Nếu cài `.NET 10 SDK` cục bộ tại `%USERPROFILE%\.dotnet`, chạy lệnh sau ở đầu mỗi cửa sổ PowerShell trước khi dùng `dotnet`:

```powershell
$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"; $env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
```

> **Lưu ý:** Trên máy bật Windows Smart App Control, nếu chạy trực tiếp file `.exe` trong `bin\Debug` bị chặn thì hãy chạy thông qua `dotnet run --project ...` (hoặc `dotnet "<đường-dẫn-dll>"`).

### Lệnh build cả 6 solution

```powershell
dotnet build "tuần 1/AuctionApi.slnx"
dotnet build "tuần 2/AuctionRest.slnx"
dotnet build "tuần 3/AuctionSignalR.slnx"
dotnet build "tuần 4/AuctionGraphql.slnx"
dotnet build "tuần 5/AuctionGrpc.slnx"
dotnet build "tuần 6/AuctionMessaging.slnx"
```

---

## 3. Bài 1.2 – ASP.NET Core Minimal Web API (`tuần 1`)

- **Solution:** `tuần 1/AuctionApi.slnx`
- **Mã nguồn:** `tuần 1/src/AuctionApi/Program.cs`
- **Service & DTO:** `BidSequenceService` (`Singleton`, `int` + `Interlocked.Increment`), `PlaceBidRequest`, `BidResponse`, `AuctionStatusResponse`, `ApiError`.

### Endpoints

| Method | Route | Mô tả |
| :--- | :--- | :--- |
| `GET` | `/` | Kiểm tra trạng thái service (`{ service = "AuctionApi", status = "running" }`) |
| `GET` | `/auctions/{title}?status=...` | Trả trạng thái phiên đấu giá (`closed` nếu `status=closed`, mặc định `open`) |
| `POST` | `/bids` | Tạo lượt đặt giá mới (`201 Created` + `BidResponse`, hoặc `400 Bad Request` + `ApiError`) |

### Chạy server (cổng `5081`) & kiểm thử `curl.exe -i`

**Tab 1 – Chạy server:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 1"
dotnet run --project src/AuctionApi/AuctionApi.csproj --urls http://localhost:5081
```

**Tab 2 – Kiểm thử trên PowerShell (`--%` để giữ nguyên dấu ngoặc kép JSON):**
```powershell
# GET / -> 200 OK
curl.exe -i http://localhost:5081/

# GET /auctions/{title} (mặc định open) -> 200 OK
curl.exe -i http://localhost:5081/auctions/DongHoOmega

# GET /auctions/{title}?status=closed -> 200 OK
curl.exe -i "http://localhost:5081/auctions/DongHoOmega?status=closed"

# POST /bids hợp lệ lần 1 (tự động Trim tên, bidId = 1) -> 201 Created
curl.exe --% -i -X POST http://localhost:5081/bids -H "Content-Type: application/json" -d "{\"bidderName\":\"  Nguyen Van A  \",\"amount\":1500000}"

# POST /bids hợp lệ lần 2 (bidId = 2) -> 201 Created
curl.exe --% -i -X POST http://localhost:5081/bids -H "Content-Type: application/json" -d "{\"bidderName\":\"Tran Thi B\",\"amount\":2000000}"

# POST /bids không hợp lệ -> 400 Bad Request + ApiError (INVALID_BID)
curl.exe --% -i -X POST http://localhost:5081/bids -H "Content-Type: application/json" -d "{\"bidderName\":\"   \",\"amount\":0}"
```

### Tóm tắt lý thuyết báo cáo (Bài 1.2)

- **`Singleton`:** `BidSequenceService` chỉ được tạo 1 thể hiện duy nhất trong suốt vòng đời ứng dụng, giúp bộ đếm `BidId` tăng liên tục qua mọi request.
- **`Interlocked.Increment`:** Thực hiện phép tăng biến đếm `int` nguyên tử (atomic) và an toàn đa luồng khi nhiều client gửi `POST /bids` đồng thời.
- **Mất dữ liệu khi restart:** Biến đếm nằm trong RAM của tiến trình server nên khi khởi động lại sẽ reset về `0`.
- **Route / Query / JSON Body:** Route (`/auctions/{title}`) định danh tài nguyên trên URL; Query (`?status=closed`) truyền tham số tùy chọn/lọc; JSON Body (`POST /bids`) mang payload JSON để tạo dữ liệu mới.

---

## 4. Bài 2.2 – RESTful API & Console Client (`tuần 2`)

- **Solution:** `tuần 2/AuctionRest.slnx`
- **Mã nguồn API:** `tuần 2/src/Auction.Api/Program.cs`
- **Mã nguồn Client:** `tuần 2/src/Auction.Client/Program.cs`
- **DTO:** `AuctionDto`, `CreateAuctionRequest`, `ApiError`.

### Endpoints

| Method | Route | Mô tả |
| :--- | :--- | :--- |
| `GET` | `/` | Kiểm tra trạng thái API (`{ service = "Auction.Api", status = "running" }`) |
| `GET` | `/auctions?keyword=...` | Lấy danh sách phiên đấu giá, hỗ trợ lọc theo `Title` không phân biệt hoa thường |
| `GET` | `/auctions/{id:int}` | Lấy chi tiết theo `id` nguyên (`200 OK` hoặc `404 Not Found` + `AUCTION_NOT_FOUND`) |
| `POST` | `/auctions` | Tạo phiên đấu giá mới (`201 Created` + `Location`, hoặc `400 Bad Request` + `INVALID_AUCTION`) |

### Chạy API, Console Client (`5100`) & kiểm thử `curl.exe -i`

**Tab 1 – Chạy API:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 2"
dotnet run --project src/Auction.Api/Auction.Api.csproj --urls http://localhost:5100
```

**Tab 2 – Chạy Console Client:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 2"
dotnet run --project src/Auction.Client/Auction.Client.csproj -- http://localhost:5100
```

**Kiểm thử đầy đủ các HTTP status code với `curl.exe -i`:**
```powershell
# 200 OK - Kiểm tra API & danh sách
curl.exe -i http://localhost:5100/
curl.exe -i http://localhost:5100/auctions

# 200 OK - Lọc theo từ khóa
curl.exe -i "http://localhost:5100/auctions?keyword=omega"

# 200 OK - Chi tiết ID = 1
curl.exe -i http://localhost:5100/auctions/1

# 201 Created - Tạo mới hợp lệ + header Location
curl.exe --% -i -X POST http://localhost:5100/auctions -H "Content-Type: application/json" -d "{\"title\":\"Dau gia tuong dong co\",\"description\":\"Hang suu tam\",\"startingPrice\":3200000}"

# 400 Bad Request - Tiêu đề rỗng, giá âm -> INVALID_AUCTION
curl.exe --% -i -X POST http://localhost:5100/auctions -H "Content-Type: application/json" -d "{\"title\":\"\",\"description\":\"Loi\",\"startingPrice\":-50000}"

# 404 Not Found - Không tồn tại ID -> AUCTION_NOT_FOUND
curl.exe -i http://localhost:5100/auctions/999

# 404 Not Found - Sai kiểu route constraint :int
curl.exe -i http://localhost:5100/auctions/abc
```

### Trả lời 4 câu hỏi báo cáo (Bài 2.2)

1. **DTO đầu vào / đầu ra:** `CreateAuctionRequest` là DTO đầu vào (`Title`, `Description`, `StartingPrice`), không cho client tự gán `Id`; `AuctionDto` là DTO đầu ra chứa `Id` do server cấp; `ApiError` chuẩn hóa thông tin lỗi trả về.
2. **`201 Created` vs `200 OK`:** `200 OK` dùng khi truy vấn dữ liệu (`GET`); `201 Created` dùng khi tạo mới tài nguyên thành công (`POST`), kèm header `Location` trỏ đến URI tài nguyên mới (`/auctions/{id}`).
3. **Ý nghĩa `:int` trong `/auctions/{id:int}`:** Ràng buộc route chỉ khớp khi `id` là số nguyên hợp lệ; nếu truyền chữ (`/auctions/abc`) sẽ trả `404 Not Found` ngay tại tầng routing.
4. **Mất dữ liệu khi restart:** `List<AuctionDto>` và `nextId` lưu trong RAM của tiến trình, nên khi restart server chỉ còn lại 3 phiên đấu giá mẫu khởi tạo ban đầu.

---

## 5. Bài 3.2 – SignalR thời gian thực (`tuần 3`)

- **Solution:** `tuần 3/AuctionSignalR.slnx`
- **Mã nguồn Hub + API:** `tuần 3/src/AuctionHub.Api/Program.cs`
- **Mã nguồn Bidder Client:** `tuần 3/src/Bidder.Client/Program.cs`
- **Package sử dụng:** `Microsoft.AspNetCore.SignalR.Client` (`10.0.0`)

### Các phương thức trên `AuctionHub` (`/hubs/auction`)

| Phương thức Hub | Phạm vi gửi (`Clients`) | Sự kiện client lắng nghe |
| :--- | :--- | :--- |
| `VerifyBidder(string bidderName)` | `Clients.Caller` | `CallerResponse` (`[Caller]`) |
| `BroadcastAuctionNotice(string message)` | `Clients.All` | `BroadcastMessage` (`[Broadcast]`) |
| `JoinAuction(string auctionGroup)` | `Groups.AddToGroupAsync` + `Clients.Group` | `GroupMessage` (`[Group]`) |
| `SubmitLiveBid(string auctionGroup, string bidderName, decimal amount)` | `Clients.Group(auctionGroup)` | `GroupMessage` (`[Group]`) |
| `OnConnectedAsync` / `OnDisconnectedAsync` | `Clients.All` | `SystemMessage` (`[System]`) |

### Hướng dẫn chạy 3 tab terminal (`5200`)

**Tab 1 – Chạy SignalR Hub Server:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 3"
dotnet run --project src/AuctionHub.Api/AuctionHub.Api.csproj --urls http://localhost:5200
```

**Tab 2 – Chạy Client mặc định (tham gia nhóm `auction-1` và đặt giá `1,500,000 VND`):**
```powershell
cd "d:\AuctionSystem_Practice\tuần 3"
dotnet run --project src/Bidder.Client/Bidder.Client.csproj -- http://localhost:5200
```

**Tab 3 – Chạy Client `--no-join` (không tham gia nhóm `auction-1`):**
```powershell
cd "d:\AuctionSystem_Practice\tuần 3"
dotnet run --project src/Bidder.Client/Bidder.Client.csproj -- http://localhost:5200 --no-join
```

### Kịch bản quan sát & kiểm thử Reconnect

- **`Caller`:** Chỉ client gọi `VerifyBidder` mới nhận dòng `[Caller]`.
- **`All`:** Cả Tab 2 và Tab 3 đều nhận `[System]` (vào/rời hệ thống) và `[Broadcast]` (`BroadcastAuctionNotice`).
- **`Group`:** Chỉ Tab 2 nhận `[Group]` của phòng `auction-1`; Tab 3 (`--no-join`) không nhận tin `[Group]`.
- **`Reconnect`:** Khi 2 Client đang chờ phím, bấm `Ctrl+C` ở Tab 1 để tắt server rồi chạy lại ngay sau vài giây -> Client tự in `[Lifecycle] Đang kết nối lại...`, khi kết nối lại thành công sẽ nhận `ConnectionId` mới và Tab 2 tự động gọi lại `JoinAuction("auction-1")` trong `connection.Reconnected`.

### Tóm tắt lý thuyết báo cáo (Bài 3.2)

- **`AddSignalR`:** Đăng ký các dịch vụ SignalR vào DI container.
- **`MapHub<AuctionHub>("/hubs/auction")`:** Ánh xạ endpoint Hub cho quá trình negotiate giao thức (WebSockets/SSE/Long Polling) và điều phối lời gọi RPC.
- **`HubConnection`:** Lớp client quản lý kết nối hai chiều tới Hub trên server.
- **`On<string>`:** Đăng ký callback lắng nghe thông điệp từ server theo tên sự kiện.
- **`InvokeAsync`:** Gọi bất đồng bộ phương thức trên Hub từ client và chờ server hoàn tất xử lý.
- **`Context.ConnectionId`:** Định danh duy nhất của mỗi kết nối đang mở tại server (thay đổi sau mỗi lần kết nối lại).
- **Giới hạn của `WithAutomaticReconnect()`:** Mặc định chỉ thử reconnect tối đa 4 lần (`0s`, `2s`, `10s`, `30s`) rồi đóng hẳn kết nối (`Closed`); không tự phát lại tin nhắn bị lỡ khi mất mạng; và do `ConnectionId` bị đổi mới nên client phải tự gọi lại `JoinAuction` trong `Reconnected` để không bị mất nhóm cũ.

---

## 6. Bài 4.2 – GraphQL giản lược (`tuần 4`)

- **Solution:** `tuần 4/AuctionGraphql.slnx`
- **Mã nguồn API:** `tuần 4/src/AuctionGraphqlApi/Program.cs`
- **Mã nguồn Client:** `tuần 4/src/AuctionGraphqlClient/Program.cs`
- **Mô hình & Kiểu dữ liệu:** `Auction(Id, Title, Seller, StartingPrice, Status)`, `GraphqlRequest(Query)`, `GraphqlResponse(Data, Errors, HasErrors)`

### Endpoints

| Method | Route | Mô tả |
| :--- | :--- | :--- |
| `GET` | `/` | Kiểm tra trạng thái dịch vụ (`{ service = "AuctionGraphqlApi", endpoint = "/graphql", status = "running" }`) |
| `POST` | `/graphql` | Phân tích truy vấn `{ auctions { ... } }` bằng regex, trả `200 OK` kèm `data.auctions` hoặc `400 Bad Request` kèm `errors` |

### Chạy API, Console Client (`5200`) & kiểm thử `curl.exe -i`

**Tab 1 – Chạy API:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 4"
dotnet run --project src/AuctionGraphqlApi/AuctionGraphqlApi.csproj --urls http://localhost:5200
```

**Tab 2 – Chạy Console Client (tự gửi 3 truy vấn A, B, C):**
```powershell
cd "d:\AuctionSystem_Practice\tuần 4"
dotnet run --project src/AuctionGraphqlClient/AuctionGraphqlClient.csproj -- http://localhost:5200
```

**Kiểm thử các ca biên bằng `curl.exe --% -i`:**
```powershell
# Đổi thứ tự trường -> 200 OK
curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"{ auctions { status title id } }\"}"

# Truy vấn rỗng -> 400 Bad Request
curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"   \"}"

# Sai cấu trúc -> 400 Bad Request
curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"{ bids { id } }\"}"

# Trùng trường (tự loại trùng) -> 200 OK
curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"{ auctions { id title id } }\"}"

# Sai hoa thường (Title thay vì title) -> 400 Bad Request
curl.exe --% -i -X POST http://localhost:5200/graphql -H "Content-Type: application/json" -d "{\"query\":\"{ auctions { id Title } }\"}"
```

### Tóm tắt lý thuyết báo cáo (Bài 4.2)

- **Vai trò SDL & `[Auction!]!`:** SDL mô tả hợp đồng schema tách biệt khỏi kiểu C# `Auction`; dấu `!` ngoài nghĩa là trường `auctions` luôn trả về một danh sách không `null`, còn dấu `!` trong nghĩa là từng phần tử `Auction` trong danh sách không được `null`.
- **Vai trò 3 hàm xử lý:** `ParseAuctionFields` chuẩn hóa khoảng trắng và trích tên trường bằng regex (loại trùng, giữ thứ tự); `ShapeAuction` chọn đúng các trường được yêu cầu vào `Dictionary<string, object?>`; `ExecuteQuery` kiểm tra rỗng, cấu trúc, đối chiếu tập 5 trường hợp lệ và đóng gói `GraphqlResponse`.
- **Lý do client dùng `JsonElement?`:** Hình dạng `data` thay đổi linh hoạt theo các trường client yêu cầu (2 trường ở A, 5 trường ở B), nên dùng `JsonElement?` giúp deserialization được mọi shape mà không cần tạo sẵn nhiều DTO cố định.
- **Giới hạn so với engine GraphQL đầy đủ:** Dùng regex nên chưa hỗ trợ alias, fragment, nested selection, argument, variable, mutation hay schema introspection. Việc trả HTTP `400` cho query lỗi là lựa chọn học tập; các GraphQL server chuẩn thường trả HTTP `200` kèm trường `errors` trong body JSON.

---

## 7. Bài 5.2 – Dịch vụ tính toán gRPC (`tuần 5`)

- **Solution:** `tuần 5/AuctionGrpc.slnx`
- **Hợp đồng Protobuf:** `tuần 5/src/AuctionGrpcService/Protos/auction_calc.proto`
- **Server:** `tuần 5/src/AuctionGrpcService/Services/AuctionCalculatorService.cs`, `tuần 5/src/AuctionGrpcService/Program.cs` (`Grpc.AspNetCore 2.85.0`)
- **Client:** `tuần 5/src/AuctionGrpcClient/Program.cs` (`Google.Protobuf 3.37.1`, `Grpc.Net.Client 2.85.0`, `Grpc.Tools 2.86.0`)

### Hợp đồng RPC (`AuctionCalculator`)

| Unary RPC | Ý nghĩa trong Đề tài 10 | Đầu vào / Đầu ra |
| :--- | :--- | :--- |
| `AddBidStep` | Cộng bước giá (`a + b`) | `CalcRequest` -> `CalcReply` |
| `SubtractDeposit` | Trừ tiền đặt cọc (`a - b`) | `CalcRequest` -> `CalcReply` |
| `MultiplyLotTotal` | Nhân tổng lô đấu giá (`a * b`) | `CalcRequest` -> `CalcReply` |
| `DivideSplitShare` | Chia đều số phần (`a / b`, `b == 0` -> `InvalidArgument`) | `CalcRequest` -> `CalcReply` |

### Chạy Server & Client (`5200`, HTTP/2 h2c)

**Tab 1 – Chạy gRPC Server:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 5"
dotnet run --project src/AuctionGrpcService/AuctionGrpcService.csproj --urls http://localhost:5200
```

**Tab 2 – Chạy Console Client (kiểm thử 4 phép tính, chia 0, deadline, cancellation):**
```powershell
cd "d:\AuctionSystem_Practice\tuần 5"
dotnet run --project src/AuctionGrpcClient/AuctionGrpcClient.csproj -- http://localhost:5200
```

---

## 8. Bài 6.2 – RabbitMQ Queue & Worker (`tuần 6`)

- **Solution:** `tuần 6/AuctionMessaging.slnx`
- **Contract dùng chung:** `tuần 6/src/AuctionMessaging.Contracts/Messages.cs` (`QueueNames.TaskQueue = "auction.task.queue"`, `AuctionTaskMessage`)
- **Sender:** `tuần 6/src/AuctionTaskSender/Program.cs` (`RabbitMQ.Client 7.3.1`, hỗ trợ cờ `--bad-json`)
- **Worker:** `tuần 6/src/AuctionTaskWorker/Program.cs` (`RabbitMQ.Client 7.3.1`, hỗ trợ `--delay-ms <ms>` và `--test-requeue-once`)

### Chạy 3 terminal (Docker RabbitMQ, Worker, Sender)

**Tab 1 – Khởi động RabbitMQ (mở Docker Desktop trước):**
```powershell
docker run --name demo-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```
*(Truy cập giao diện quản trị tại `http://localhost:15672`, đăng nhập `guest` / `guest`.)*

**Tab 2 – Chạy Worker:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 6"
dotnet run --project src/AuctionTaskWorker/AuctionTaskWorker.csproj
```

**Tab 3 – Chạy Sender:**
```powershell
cd "d:\AuctionSystem_Practice\tuần 6"
dotnet run --project src/AuctionTaskSender/AuctionTaskSender.csproj
```

### Cờ hỗ trợ kiểm thử nhanh (Bước 10 & 11)

- Gửi JSON lỗi để test `BasicNackAsync(..., requeue: false)`: `dotnet run --project src/AuctionTaskSender/AuctionTaskSender.csproj -- --bad-json`
- Test lỗi tạm thời & giao lại 1 lần (`requeue: true`): `dotnet run --project src/AuctionTaskWorker/AuctionTaskWorker.csproj -- --test-requeue-once`
- Giữ trạng thái `Unacked` 10 giây để test dừng worker trước khi `ack`: `dotnet run --project src/AuctionTaskWorker/AuctionTaskWorker.csproj -- --delay-ms 10000`
