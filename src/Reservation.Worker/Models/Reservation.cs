namespace Reservation.Worker.Models;

public class Reservation
{
    public int Id { get; set; }

    public int BookId { get; set; }

    public int UserId { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }
}