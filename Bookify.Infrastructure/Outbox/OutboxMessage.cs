namespace Bookify.Infrastructure.Outbox;

public sealed class OutboxMessage
{
	public OutboxMessage(Guid id, DateTime occurredOnUtc, string type, string content)
	{
		Id = id;
		OccrredOnUtc = occurredOnUtc;
		Type = type;
		Content = content;
	}

	private OutboxMessage()
	{

	}

	public Guid Id { get; init; }
	public DateTime OccrredOnUtc { get; init; }
	public string Type { get; init; }
	public string Content { get; init; }
	public DateTime? ProcessedOnUtc { get; init; }
	public string? Error { get; init; }
}
