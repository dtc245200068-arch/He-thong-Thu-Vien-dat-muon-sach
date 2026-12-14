namespace Reservation.Worker.Messaging;

public class RabbitMqOptions
{
    public string HostName { get; set; } = "localhost";

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "library";

    public string Password { get; set; } = string.Empty;

    public string QueueName { get; set; }
        = "library.reservations";
}