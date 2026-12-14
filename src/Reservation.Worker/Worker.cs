
using System.Text.Json;
using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Reservation.Worker.Data;
using Reservation.Worker.Messaging;

namespace Reservation.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;

    public Worker(
        ILogger<Worker> logger,
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Loi RabbitMQ. Thu lai sau 5 giay.");

                await Task.Delay(5000, stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            AutomaticRecoveryEnabled = true
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer =
            new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (sender, ea) =>
        {
            try
            {
                var message =
                    JsonSerializer.Deserialize<ReservationMessage>(
                        ea.Body.Span,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (message == null ||
                    message.ReservationId <= 0)
                {
                    await channel.BasicRejectAsync(
                        ea.DeliveryTag,
                        requeue: false);

                    return;
                }

                _logger.LogInformation(
                    "Nhan yeu cau dat muon: {ReservationId}",
                    message.ReservationId);

                await ProcessReservationAsync(
                    message.ReservationId,
                    stoppingToken);

                await channel.BasicAckAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false);
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    ex,
                    "Thong diep JSON khong hop le.");

                await channel.BasicRejectAsync(
                    ea.DeliveryTag,
                    requeue: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Loi xu ly yeu cau dat muon.");

                await Task.Delay(2000, stoppingToken);

                await channel.BasicNackAsync(
                    deliveryTag: ea.DeliveryTag,
                    multiple: false,
                    requeue: true);
            }
        };

        await channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Reservation Worker dang lang nghe queue: {Queue}",
            _options.QueueName);

        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }

    private async Task ProcessReservationAsync(
        int reservationId,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<WorkerDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var reservation = await db.Reservations
            .FirstOrDefaultAsync(
                r => r.Id == reservationId,
                cancellationToken);

        if (reservation == null)
        {
            _logger.LogWarning(
                "Khong tim thay yeu cau: {Id}",
                reservationId);

            return;
        }

        // Khong xu ly trung yeu cau
        if (reservation.Status != "Pending")
        {
            _logger.LogInformation(
                "Yeu cau {Id} da duoc xu ly.",
                reservationId);

            return;
        }

        var book = await db.Books
            .FirstOrDefaultAsync(
                b => b.Id == reservation.BookId,
                cancellationToken);

        // Kiem tra so sach kha dung
        if (book == null || book.AvailableCopies <= 0)
        {
            reservation.Status = "Rejected";
        }
        else
        {
            book.AvailableCopies -= 1;

            reservation.Status = "Reserved";
        }

        reservation.ProcessedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Yeu cau {Id}: {Status}",
            reservation.Id,
            reservation.Status);
    }
}
