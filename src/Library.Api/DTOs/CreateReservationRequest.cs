namespace Library.Api.DTOs;

public record CreateReservationRequest(
    int BookId,
    int UserId
);