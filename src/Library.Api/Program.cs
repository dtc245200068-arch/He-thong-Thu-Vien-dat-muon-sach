
using Microsoft.EntityFrameworkCore;
using Library.Api.Data;
using Library.Api.Models;
using Library.Api.DTOs;
using Library.Api.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Dang ky ket noi SQL Server
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Dang ky cau hinh RabbitMQ
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMQ"));

// Dang ky RabbitMQ Publisher
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

// Khoi tao du lieu nguoi dung mau
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    if (!db.Users.Any())
    {
        db.Users.AddRange(
            new User
            {
                FullName = "Nguyen Van An",
                Email = "an@gmail.com"
            },
            new User
            {
                FullName = "Tran Thi Binh",
                Email = "binh@gmail.com"
            },
            new User
            {
                FullName = "Le Van Nam",
                Email = "nam@gmail.com"
            }
        );

        db.SaveChanges();

        Console.WriteLine("Da them nguoi dung mau.");
    }
}

// Khoi tao du lieu sach mau
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    if (!db.Books.Any())
    {
        db.Books.AddRange(
            new Book
            {
                Title = "Lap trinh C#",
                Author = "Jon Skeet",
                Description = "Kien thuc lap trinh C#",
                TotalCopies = 10,
                AvailableCopies = 10
            },
            new Book
            {
                Title = "Clean Code",
                Author = "Robert C. Martin",
                Description = "Ky thuat viet ma nguon sach",
                TotalCopies = 8,
                AvailableCopies = 8
            },
            new Book
            {
                Title = "Clean Architecture",
                Author = "Robert C. Martin",
                Description = "Kien truc phan mem",
                TotalCopies = 5,
                AvailableCopies = 5
            },
            new Book
            {
                Title = "Designing Data-Intensive Applications",
                Author = "Martin Kleppmann",
                Description = "Thiet ke he thong du lieu phan tan",
                TotalCopies = 7,
                AvailableCopies = 7
            },
            new Book
            {
                Title = "The Pragmatic Programmer",
                Author = "David Thomas",
                Description = "Ky nang lap trinh phan mem",
                TotalCopies = 6,
                AvailableCopies = 6
            }
        );

        db.SaveChanges();

        Console.WriteLine("Da them du lieu sach mau.");
    }
}

// API kiem tra trang thai he thong
app.MapGet("/", () =>
{
    return Results.Ok(new
    {
        service = "Library.Api",
        project = "Distributed Library System",
        status = "running"
    });
});

// API kiem tra trang thai dich vu
app.MapGet("/api/status", () =>
{
    return Results.Ok(new
    {
        service = "Library.Api",
        status = "OK",
        timestamp = DateTime.UtcNow
    });
});

// API lay danh sach sach
// GET /books
app.MapGet("/books", async (AppDbContext db) =>
{
    var books = await db.Books.ToListAsync();

    return Results.Ok(books);
});

// API lay chi tiet sach theo ID
// GET /books/{id}
app.MapGet("/books/{id:int}", async (
    int id,
    AppDbContext db) =>
{
    var book = await db.Books.FindAsync(id);

    if (book == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay sach"
        });
    }

    return Results.Ok(book);
});

// API gui yeu cau dat muon sach
// POST /reservations
app.MapPost("/reservations", async (
    CreateReservationRequest request,
    AppDbContext db,
    RabbitMqPublisher publisher) =>
{
    if (request.BookId <= 0 || request.UserId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "BookId va UserId khong hop le"
        });
    }

    var book = await db.Books.FindAsync(request.BookId);

    if (book == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay sach"
        });
    }

    var user = await db.Users.FindAsync(request.UserId);

    if (user == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay nguoi dung"
        });
    }

    var reservation = new Reservation
    {
        BookId = request.BookId,
        UserId = request.UserId,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow
    };

    db.Reservations.Add(reservation);

    await db.SaveChangesAsync();

    // Gui thong diep dat muon sach vao RabbitMQ
    await publisher.PublishAsync(
        new ReservationMessage(
            reservation.Id,
            reservation.BookId,
            reservation.UserId
        )
    );

    return Results.Created(
        $"/reservations/{reservation.Id}",
        new
        {
            reservation.Id,
            reservation.BookId,
            reservation.UserId,
            reservation.Status,
            reservation.CreatedAt
        });
});

// API tra cuu trang thai yeu cau dat muon
// GET /reservations/{id}
app.MapGet("/reservations/{id:int}", async (
    int id,
    AppDbContext db) =>
{
    var reservation = await db.Reservations
        .Where(r => r.Id == id)
        .Select(r => new
        {
            r.Id,
            r.BookId,
            BookTitle = r.Book.Title,
            r.UserId,
            UserName = r.User.FullName,
            r.Status,
            r.CreatedAt,
            r.ProcessedAt
        })
        .FirstOrDefaultAsync();

    if (reservation == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay yeu cau dat muon"
        });
    }

    return Results.Ok(reservation);
});

// API lay danh sach dat muon cua nguoi dung
// GET /users/{userId}/reservations
app.MapGet("/users/{userId:int}/reservations", async (
    int userId,
    AppDbContext db) =>
{
    var user = await db.Users.FindAsync(userId);

    if (user == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay nguoi dung"
        });
    }

    var reservations = await db.Reservations
        .Where(r => r.UserId == userId)
        .OrderByDescending(r => r.CreatedAt)
        .Select(r => new
        {
            r.Id,
            r.BookId,
            BookTitle = r.Book.Title,
            r.UserId,
            r.Status,
            r.CreatedAt,
            r.ProcessedAt
        })
        .ToListAsync();

    return Results.Ok(reservations);
});
// API muon sach
app.MapPost("/reservations/{id:int}/borrow", async (
    int id, AppDbContext db) =>
{
    await using var transaction =
        await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

    var reservation = await db.Reservations.FindAsync(id);

    if (reservation == null)
        return Results.NotFound(new
        {
            message = "Khong tim thay yeu cau dat muon"
        });

    if (reservation.Status != "Reserved")
        return Results.BadRequest(new
        {
            message = "Yeu cau chua duoc xac nhan dat muon",
            currentStatus = reservation.Status
        });

    reservation.Status = "Borrowed";

    await db.SaveChangesAsync();
    await transaction.CommitAsync();

    return Results.Ok(new
    {
        message = "Muon sach thanh cong",
        reservation.Id,
        reservation.BookId,
        reservation.UserId,
        reservation.Status
    });
});
// API tra sach
app.MapPost("/reservations/{id:int}/return", async (
    int id, AppDbContext db) =>
{
    await using var transaction =
        await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

    var reservation = await db.Reservations.FindAsync(id);

    if (reservation == null)
        return Results.NotFound(new
        {
            message = "Khong tim thay yeu cau dat muon"
        });

    if (reservation.Status != "Borrowed")
        return Results.BadRequest(new
        {
            message = "Sach chua duoc muon hoac da tra",
            currentStatus = reservation.Status
        });

    var book = await db.Books.FindAsync(reservation.BookId);

    if (book == null)
        return Results.NotFound(new
        {
            message = "Khong tim thay sach"
        });

    if (book.AvailableCopies >= book.TotalCopies)
        return Results.Conflict(new
        {
            message = "So luong sach khong hop le"
        });

    reservation.Status = "Returned";
    book.AvailableCopies++;

    await db.SaveChangesAsync();
    await transaction.CommitAsync();

    return Results.Ok(new
    {
        message = "Tra sach thanh cong",
        reservation.Id,
        reservation.BookId,
        reservation.UserId,
        reservation.Status,
        book.AvailableCopies
    });
});

app.Run();
