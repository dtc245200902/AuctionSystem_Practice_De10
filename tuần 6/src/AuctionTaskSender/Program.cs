using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using AuctionMessaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var sendBadJson = args.Any(a => string.Equals(a, "--bad-json", StringComparison.OrdinalIgnoreCase));
var hostArg = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(a));
var hostName = hostArg
    ?? Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

var jsonOptions = new JsonSerializerOptions
{
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

Console.WriteLine($"=== AuctionTaskSender -> RabbitMQ ({hostName}:5672, Queue={QueueNames.TaskQueue}) ===");

var factory = new ConnectionFactory
{
    HostName = hostName,
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
};

try
{
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync();

    // Khai báo queue durable để giữ thông điệp khi worker tạm tắt hoặc broker khởi động lại
    await channel.QueueDeclareAsync(
        queue: QueueNames.TaskQueue,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    if (sendBadJson)
    {
        const string invalidPayload = "{ invalid-json";
        var badBody = Encoding.UTF8.GetBytes(invalidPayload);
        var badProps = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = "BAD-JSON-TEST",
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueNames.TaskQueue,
            mandatory: false,
            basicProperties: badProps,
            body: badBody);

        Console.WriteLine($"[BAD JSON] Đã publish payload lỗi để test nack(requeue=false): {invalidPayload}");
        return;
    }

    Console.WriteLine("Nhập tên tác vụ đấu giá cần gửi (bỏ trống sẽ bỏ qua, gõ 'exit' để thoát):");
    var counter = 0;

    while (true)
    {
        Console.Write("> Nhập tác vụ: ");
        var input = Console.ReadLine();
        if (input is null)
        {
            break;
        }

        var taskName = input.TrimStart('\uFEFF').Trim();
        if (string.Equals(taskName, "exit", StringComparison.OrdinalIgnoreCase))
        {
            break;
        }

        if (string.IsNullOrWhiteSpace(taskName))
        {
            continue;
        }

        counter++;
        var priority = ((counter - 1) % 3) + 1;
        var message = new AuctionTaskMessage(
            TaskId: $"AUC-{counter:D4}",
            TaskName: taskName,
            Priority: priority,
            CreatedAt: DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(message, jsonOptions);
        var body = Encoding.UTF8.GetBytes(json);

        var props = new BasicProperties
        {
            ContentType = "application/json",
            MessageId = message.TaskId,
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: QueueNames.TaskQueue,
            mandatory: false,
            basicProperties: props,
            body: body);

        Console.WriteLine($"  [PUBLISHED] Id={message.TaskId} | Name=\"{message.TaskName}\" | Priority={message.Priority}");
        Console.WriteLine($"  [JSON] {json}");
    }

    Console.WriteLine("Đang đóng kết nối RabbitMQ...");
}
catch (BrokerUnreachableException ex)
{
    Console.WriteLine($"[Lỗi kết nối Broker] Không thể kết nối tới RabbitMQ tại '{hostName}:5672': {ex.Message}");
    Console.WriteLine("Hãy kiểm tra Docker Desktop và chạy container: docker run --name demo-rabbitmq --rm -p 5672:5672 -p 15672:15672 rabbitmq:3-management");
}
catch (OperationInterruptedException ex)
{
    Console.WriteLine($"[Lỗi AMQP] Kênh RabbitMQ bị ngắt: {ex.Message}");
}
