# Chương 4 — EF Core, PostgreSQL và Full API (EduHub)

- **Sinh viên:** Sơn Lê Lam
- **MSSV:** 0024418698
- **Môn học:** Phát triển phần mềm hướng đối tượng (`IN421107`)

## Mô tả

Hoàn thiện EduHub theo Clean Architecture, lưu dữ liệu bằng EF Core + PostgreSQL và cung cấp API đầy đủ.

| Nhiệm vụ | Nội dung đã làm | Nơi làm |
|---|---|---|
| 1. EF Core, PostgreSQL, migration, seeding | Fluent API trong `OnModelCreating`, `SeedAsync`, `AddDbContext`, tự động migrate khi khởi động, migration `Init` | `EduHubDbContext.cs`, `Program.cs`, `Migrations/` |
| 2. Repository và Unit of Work | `EfUnitOfWork`, các truy vấn của repository, đăng ký DI | `EduHub.Infrastructure/Repositories/` |
| 3. CRUD, DTO, validation, phân trang | `SearchAsync` (lọc, sắp xếp, skip/take), `EventService`, `ClubService`, `GetEventsQueryHandler`, validation trong `Requests.cs` | `EduHub.Application`, `Requests.cs` |
| 4. Registration API | Đăng ký (201/400/404/409), hủy đăng ký, danh sách đăng ký, test Moq | `RegisterForEventCommand.cs`, `RegistrationQueries.cs`, `EduHub.Tests` |
| 5. Dapper cho báo cáo | Câu SQL JOIN + GROUP BY, `QueryAsync` | `DapperEventReportQuery.cs` |
| 6. ProblemDetails và Serilog | `GlobalExceptionHandler`, `AddProblemDetails`, Serilog log có cấu trúc | `GlobalExceptionHandler.cs`, `Program.cs`, `appsettings.json` |

## Trả lời câu hỏi thiết kế

**1. Vì sao có `IEventRepository` nhưng không có `IMemberRepository` hay generic `IRepository<T>`?**
Mỗi repository tương ứng một aggregate có truy vấn riêng (sự kiện, câu lạc bộ, đăng ký), nên interface riêng giúp lớp Application test bằng Moq và không phụ thuộc EF Core. `Member` trong dự án này chỉ được đọc để kiểm tra tồn tại, việc đó đã nằm trong `IRegistrationRepository`, nên thêm `IMemberRepository` là thừa. Generic `IRepository<T>` chỉ bọc lại `DbSet<T>`, không thêm giá trị, lại che mất các truy vấn đặc thù (lọc, phân trang, đếm đăng ký).

**2. `IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work?**
- *Lý do giữ:* Lớp Application không phải tham chiếu EF Core. Repository không tự gọi `SaveChanges`, handler gọi lưu đúng một lần để mọi thay đổi của một use case nằm trong một transaction, và test bằng Moq kiểm tra được "lưu đúng một lần" hoặc "không lưu khi lỗi".
- *Lý do bỏ:* `DbContext` đã tự theo dõi thay đổi và lưu một lần, nên `IUnitOfWork` chỉ là lớp bọc mỏng quanh `SaveChangesAsync`, thêm một lớp trừu tượng mà không thêm chức năng, đặc biệt khi dự án nhỏ và không định đổi ORM.

## Chạy

```bash
docker compose up -d postgres          # DB_PORT=5433 nếu cổng 5432 đã bị chiếm
dotnet build EduHub.sln
dotnet test EduHub.sln                  # dùng SQLite in-memory và Moq, không cần PostgreSQL thật
dotnet run --project EduHub.API --urls http://localhost:5000   # tự migrate và seed ở Development
# Swagger: http://localhost:5000/swagger
```

Cổng PostgreSQL khác: đặt biến môi trường `ConnectionStrings__DefaultConnection`, ví dụ
`Host=localhost;Port=5433;Database=eduhub;Username=postgres;Password=secret`.

Chạy cả API và DB bằng Docker: `docker compose up -d --build`, Swagger tại `http://localhost:8080/swagger`.

Tạo lại migration: `dotnet ef migrations add Init --project EduHub.Infrastructure --startup-project EduHub.API`.

## Endpoint

| Method | Route | Kết quả |
|---|---|---|
| GET, POST | `/api/clubs` | 200 (phân trang, tìm kiếm) / 201, 400 |
| GET, PUT, DELETE | `/api/clubs/{id}` | 200, 404 / 204 |
| GET, POST | `/api/events` | 200 (phân trang) / 201, 400 |
| GET, PUT, DELETE | `/api/events/{id}` | 200, 404 / 200, 400, 404 / 204, 404 |
| POST | `/api/events/{eventId}/registrations` | 201 / 400 (sự kiện đầy) / 404 / 409 (đã đăng ký) |
| GET | `/api/events/{eventId}/registrations` | 200 / 404 |
| DELETE | `/api/events/{eventId}/registrations/{registrationId}` | 204 / 404 |
| GET | `/api/reports/events?minRegistered=` | 200 (Dapper) |

Mọi lỗi 4xx/5xx trả `application/problem+json` có `traceId`.
