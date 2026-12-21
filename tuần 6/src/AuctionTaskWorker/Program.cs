using System.Text;
using System.Text.Json;
using AuctionMessaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

Console.OutputEncoding = Encoding.UTF8;

var delayMs = 2000;
var testRequeueOnce = false;
string? hostArg = null;

for (var i = 0; i < args.Length; i++)
{
    if (string.Equals(args[i], "--delay-ms", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
    {
        if (int.TryParse(args[i + 1], out var parsedDelay) && parsedDelay >= 0)
        {
            delayMs = parsedDelay;
        }
        i++;
    }
    else if (string.Equals(args[i], "--test-requeue-once", StringComparison.OrdinalIgnoreCase))
    {
        testRequeueOnce = true;
    }
    else if (!args[i].StartsWith("--", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(args[i]))
    {
        hostArg = args[i].Trim();
    }
}

var hostName = hostArg
    ?? Environment.GetEnvironmentVariable("RabbitMQ__HostName")
    ?? "localhost";

Console.WriteLine($"=== AuctionTaskWorker -> RabbitMQ ({hostName}:5672, Queue={QueueNames.TaskQueue}) ===");
Console.WriteLine($"Cấu hình: delayMs={delayMs}, testRequeueOnce={testRequeueOnce}");

var factory = new ConnectionFactory
{
    HostName = hostName,
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
};

using var shutdownCts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    shutdownCts.Cancel();
};

var requeueTriggered = false;

try
{
    await using var connection = await factory.CreateConnectionAsync();
    await using var channel = await connection.CreateChannelAsync();

    // Khai báo lại đúng thông số queue như phía sender
    await channel.QueueDeclareAsync(
        queue: QueueNames.TaskQueue,
        durable: true,
        exclusive: false,
        autoDelete: false,
        arguments: null);

    // Mỗi worker chỉ giữ tối đa 1 thông điệp Unacked tại một thời điểm
    await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

    var consumer = new AsyncEventingBasicConsumer(channel);
    consumer.ReceivedAsync += async (_, eventArgs) =>
    {
        var rawJson = Encoding.UTF8.GetString(eventArgs.Body.Span);
        AuctionTaskMessage? task;

        try
        {
            task = JsonSerializer.Deserialize<AuctionTaskMessage>(rawJson);
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"[NACK requeue=false] JSON lỗi (DeliveryTag={eventArgs.DeliveryTag}): {ex.Message} | Raw={rawJson}");
            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        if (task is null || string.IsNullOrWhiteSpace(task.TaskId) || string.IsNullOrWhiteSpace(task.TaskName))
        {
            Console.WriteLine($"[NACK requeue=false] Dữ liệu thiếu TaskId/TaskName (DeliveryTag={eventArgs.DeliveryTag}) | Raw={rawJson}");
            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        if (testRequeueOnce && !eventArgs.Redelivered && !requeueTriggered)
        {
            requeueTriggered = true;
            Console.WriteLine($"[NACK requeue=true] Giả lập lỗi tạm thời cho {task.TaskId} (DeliveryTag={eventArgs.DeliveryTag}) -> trả lại queue.");
            await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
            return;
        }

        Console.WriteLine($"[RECEIVED] Id={task.TaskId} | Name=\"{task.TaskName}\" | Priority={task.Priority} | DeliveryTag={eventArgs.DeliveryTag} | Redelivered={eventArgs.Redelivered} | At={DateTimeOffset.UtcNow:HH:mm:ss}");
        if (delayMs > 0)
        {
            await Task.Delay(delayMs, shutdownCts.Token);
        }

        await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
        Console.WriteLine($"[ACK] Đã xử lý xong {task.TaskId} lúc {DateTimeOffset.UtcNow:HH:mm:ss}");
    };

    await channel.BasicConsumeAsync(
        queue: QueueNames.TaskQueue,
        autoAck: false,
        consumer: consumer);

    Console.WriteLine("Worker đang lắng nghe queue (autoAck=false). Nhấn Ctrl+C để dừng...");
    try
    {
        await Task.Delay(Timeout.Infinite, shutdownCts.Token);
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("\nĐã nhận tín hiệu dừng worker, đang đóng kết nối...");
    }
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
