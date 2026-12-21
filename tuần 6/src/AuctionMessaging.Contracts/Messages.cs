namespace AuctionMessaging.Contracts;

public static class QueueNames
{
    public const string TaskQueue = "auction.task.queue";
}

public record AuctionTaskMessage(
    string TaskId,
    string TaskName,
    int Priority,
    DateTimeOffset CreatedAt);
