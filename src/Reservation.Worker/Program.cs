using Microsoft.EntityFrameworkCore;
using Reservation.Worker;
using Reservation.Worker.Data;
using Reservation.Worker.Messaging;

var builder = Host.CreateApplicationBuilder(args);

// Dang ky SQL Server
builder.Services.AddDbContext<WorkerDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString(
            "DefaultConnection")));

// Dang ky cau hinh RabbitMQ
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMQ"));

// Dang ky Worker
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();