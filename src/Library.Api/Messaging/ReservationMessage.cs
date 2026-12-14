namespace Library.Api.Messaging;

public record ReservationMessage(
    int ReservationId,
    int BookId,
    int UserId
);