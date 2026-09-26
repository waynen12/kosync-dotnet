namespace Kosync.Database.Entities;

public class Document
{
    public int Id { get; set; }

    public string DocumentHash { get; set; } = default!;

    public int UserId { get; set; }
    public User User { get; set; } = default!;

    public int BookId { get; set; }
    public Book Book { get; set; } = default!;

    public List<SyncEvent> SyncEvents { get; set; } = new();
}
