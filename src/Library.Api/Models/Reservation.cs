namespace Library.Api.Models;

public class Reservation
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public int UserId { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    public Book Book { get; set; } = null!;

    public User User { get; set; } = null!;
}