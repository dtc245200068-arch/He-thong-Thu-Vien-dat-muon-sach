namespace Reservation.Worker.Messaging;

public record ReservationMessage(
    int ReservationId,
    int BookId,
    int UserId
);