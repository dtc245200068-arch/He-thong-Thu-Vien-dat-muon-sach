# Đề tài 20 - Hệ thống thư viện và đặt mượn sách phân tán

## Công nghệ sử dụng

- .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core
- SQL Server
- Console Client
- RabbitMQ (giai đoạn tiếp theo)

## Cấu trúc dự án

- Library.Api: Cung cấp REST API.
- Library.Client: Ứng dụng máy khách.
- Reservation.Worker: Dịch vụ xử lý yêu cầu đặt mượn.

## Chức năng đã xây dựng

- Kết nối cơ sở dữ liệu SQL Server.
- Quản lý dữ liệu sách và người dùng.
- Khởi tạo dữ liệu mẫu.
- Tra cứu danh sách và chi tiết sách.
- Tạo yêu cầu đặt mượn với trạng thái Pending.
- Tra cứu trạng thái đặt mượn.
- Tra cứu danh sách đặt mượn của người dùng.

## API

| Method | Endpoint |
|---|---|
| GET | /books |
| GET | /books/{id} |
| POST | /reservations |
| GET | /reservations/{id} |
| GET | /users/{userId}/reservations |

## Hướng dẫn cài đặt và chạy

Yêu cầu: .NET 10 SDK và SQL Server.

1. Clone repository và mở thư mục dự án.
2. Cấu hình DefaultConnection trong src/Library.Api/appsettings.json theo SQL Server trên máy.
3. Chạy các lệnh sau:

    dotnet restore
    dotnet build
    dotnet tool install --global dotnet-ef --version 10.0.0
    dotnet ef database update --project src/Library.Api --startup-project src/Library.Api

Nếu đã cài dotnet-ef phiên bản tương thích thì bỏ qua bước cài công cụ.

4. Khởi động API:

    dotnet run --project src/Library.Api --urls http://localhost:5000

5. Truy cập:

    http://localhost:5000/books

## Kế hoạch tiếp theo

- Tích hợp RabbitMQ.
- Xử lý yêu cầu đặt mượn bất đồng bộ.
- Hoàn thiện Reservation.Worker.
- Cập nhật số lượng sách khả dụng.
- Hoàn thiện các trạng thái đặt mượn.
- Hoàn thiện Library.Client.