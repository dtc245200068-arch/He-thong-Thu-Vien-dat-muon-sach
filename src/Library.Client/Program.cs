using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

var apiUrl = Environment.GetEnvironmentVariable("LIBRARY_API_URL")
    ?? "http://localhost:5000";

using var client = new HttpClient
{
    BaseAddress = new Uri(apiUrl),
    Timeout = TimeSpan.FromSeconds(30)
};

while (true)
{
    Console.Clear();

    Console.WriteLine("========================================");
    Console.WriteLine(" HE THONG THU VIEN VA DAT MUON SACH");
    Console.WriteLine("========================================");
    Console.WriteLine("1. Xem danh sach sach");
    Console.WriteLine("2. Xem chi tiet sach");
    Console.WriteLine("3. Kiem tra so sach kha dung");
    Console.WriteLine("4. Dat muon sach");
    Console.WriteLine("5. Tra cuu trang thai dat muon");
    Console.WriteLine("6. Xem danh sach dat muon cua nguoi dung");
    Console.WriteLine("7. Nhan sach");
    Console.WriteLine("8. Tra sach");
    Console.WriteLine("0. Thoat");
    Console.WriteLine("========================================");
    Console.Write("Nhap lua chon: ");

    var choice = Console.ReadLine();

    try
    {
        switch (choice)
        {
            case "1":
                await SendGet("/books");
                break;

            case "2":
            {
                int bookId = ReadId("Nhap ID sach: ");
                await SendGet($"/books/{bookId}");
                break;
            }

            case "3":
            {
                int bookId = ReadId("Nhap ID sach: ");

                var response = await client.GetAsync(
                    $"/books/{bookId}");

                if (!response.IsSuccessStatusCode)
                {
                    await ShowResponse(response);
                    break;
                }

                var json = await response.Content
                    .ReadAsStringAsync();

                using var document = JsonDocument.Parse(json);

                var book = document.RootElement;

                Console.WriteLine(
                    $"Ten sach: {book.GetProperty("title").GetString()}");

                Console.WriteLine(
                    $"Tong so sach: {book.GetProperty("totalCopies").GetInt32()}");

                Console.WriteLine(
                    $"So sach kha dung: {book.GetProperty("availableCopies").GetInt32()}");

                break;
            }

            case "4":
            {
                int bookId = ReadId("Nhap ID sach: ");
                int userId = ReadId("Nhap ID nguoi dung: ");

                var request = new
                {
                    bookId,
                    userId
                };

                var response = await client.PostAsJsonAsync(
                    "/reservations", request);

                await ShowResponse(response);
                break;
            }

            case "5":
            {
                int id = ReadId("Nhap ID yeu cau: ");
                await SendGet($"/reservations/{id}");
                break;
            }

            case "6":
            {
                int userId = ReadId("Nhap ID nguoi dung: ");

                await SendGet(
                    $"/users/{userId}/reservations");

                break;
            }

            case "7":
            {
                int id = ReadId("Nhap ID yeu cau: ");

                var response = await client.PostAsync(
                    $"/reservations/{id}/borrow", null);

                await ShowResponse(response);
                break;
            }

            case "8":
            {
                int id = ReadId("Nhap ID yeu cau: ");

                var response = await client.PostAsync(
                    $"/reservations/{id}/return", null);

                await ShowResponse(response);
                break;
            }

            case "0":
                Console.WriteLine("Tam biet!");
                return;

            default:
                Console.WriteLine("Lua chon khong hop le.");
                break;
        }
    }
    catch (HttpRequestException)
    {
        Console.WriteLine(
            "Khong the ket noi den Library API.");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine(
            "Qua thoi gian cho phan hoi tu API.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Loi: {ex.Message}");
    }

    Console.WriteLine();
    Console.WriteLine("Nhan Enter de tiep tuc...");
    Console.ReadLine();
}

async Task SendGet(string url)
{
    using var response = await client.GetAsync(url);
    await ShowResponse(response);
}

async Task ShowResponse(HttpResponseMessage response)
{
    using (response)
    {
        Console.WriteLine(
            $"HTTP {(int)response.StatusCode} - {response.StatusCode}");

        var content = await response.Content
            .ReadAsStringAsync();

        try
        {
            using var document = JsonDocument.Parse(content);

            Console.WriteLine(JsonSerializer.Serialize(
                document.RootElement,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                }));
        }
        catch (JsonException)
        {
            Console.WriteLine(content);
        }
    }
}

int ReadId(string message)
{
    while (true)
    {
        Console.Write(message);

        if (int.TryParse(Console.ReadLine(), out int id)
            && id > 0)
        {
            return id;
        }

        Console.WriteLine("ID phai la so nguyen duong.");
    }
}