# Chương 4 — EF Core, PostgreSQL và Full API (EduHub)

- **Sinh viên:** Sơn Lê Lam
- **MSSV:** 0024418698
- **Môn học:** Phát triển phần mềm hướng đối tượng (`IN421107`)

## Mô tả

Mở rộng hệ thống **EduHub** từ lưu trữ bộ nhớ sang **PostgreSQL 16** với **Entity Framework Core**, kết hợp **Dapper** cho truy vấn báo cáo, chuẩn hóa xử lý lỗi theo **ProblemDetails (RFC 9457)** và ghi log có cấu trúc bằng **Serilog**.

## Nhiệm vụ đã hoàn thành

| Nhiệm vụ | Nội dung thực hiện | Tệp chính |
|---|---|---|
| 1. EF Core, PostgreSQL, migration, seeding | Cấu hình Fluent API (`members`, `clubs`, `events`, `registrations`), unique index cho `StudentId`, `Email` và `(MemberId, EventId)`, hàm `SeedAsync` (3 CLB, 2 sự kiện, 3 thành viên), tự động migrate + seed khi `Database:AutoMigrate = true` (mặc định ở `Development`) và tạo migration `Init` | `EduHub.Infrastructure/Persistence/EduHubDbContext.cs`, `EduHub.Infrastructure/Migrations/*`, `EduHub.API/Program.cs` |
| 2. Repository & Unit of Work | Triển khai `EfUnitOfWork`, `EfClubRepository`, `EfEventRepository`, `EfRegistrationRepository` và đăng ký DI (`AddScoped`) | `EduHub.Infrastructure/Repositories/*.cs`, `EduHub.API/Program.cs` |
| 3. CRUD, DTO, validation, phân trang | Triển khai `SearchAsync` lọc/sắp xếp/cắt trang trong SQL (`AsNoTracking`), `ClubService.SearchAsync`, `EventService.CreateAsync`/`UpdateAsync`, `GetEventsQueryHandler` và DataAnnotations (`Required`, `StringLength`, `FutureDate`, `Range`) | `EduHub.Application/*`, `EduHub.API/Contracts/Requests.cs` |
| 4. Registration API & Moq unit test | Hoàn thiện `RegisterForEventCommandHandler` (kiểm tra lần lượt Event 404, Member 404, trùng đăng ký 409, đầy sức chứa 400), `CancelRegistrationCommandHandler` (đổi `Status = "Cancelled"`), hoàn thiện và bỏ `Skip` cho 4 unit test Moq | `EduHub.Application/Registrations/*.cs`, `EduHub.Tests/Registrations/RegisterForEventTests.cs` |
| 5. Dapper cho báo cáo | Viết SQL thuần tham số hóa `@minRegistered` (`JOIN clubs`, `LEFT JOIN registrations` bỏ `Cancelled`, `GROUP BY`, `HAVING`, `ORDER BY`) qua `GetDbConnection()` và `CommandDefinition` | `EduHub.Infrastructure/Reports/DapperEventReportQuery.cs` |
| 6. ProblemDetails & Serilog | Triển khai `GlobalExceptionHandler` (`IExceptionHandler`) map exception sang `404/409/400/500` chuẩn `application/problem+json` kèm `traceId`, ẩn chi tiết lỗi 500 ngoài `Development`; cấu hình Serilog Console + `UseSerilogRequestLogging()` | `EduHub.API/Middleware/GlobalExceptionHandler.cs`, `EduHub.API/Program.cs`, `EduHub.API/appsettings.json` |

## Ghi chú thiết kế *(đánh dấu để rà soát và chỉnh lại bằng văn phong cá nhân)*

> **[Cần sinh viên đọc lại & chỉnh bằng lời của mình trước khi bảo vệ]**

1. **Vì sao dự án này có `IEventRepository` nhưng không tạo `IMemberRepository` hay generic `IRepository<T>`?**
   - Trong phạm vi Chương 4, `Member` không có luồng CRUD riêng mà chỉ được kiểm tra tồn tại và join khi xử lý đăng ký sự kiện (`IRegistrationRepository.MemberExistsAsync`, `GetByEventAsync`), nên chưa cần tách một repository độc lập.
   - Không dùng generic `IRepository<T>` vì mỗi aggregate có nhu cầu truy vấn đặc thù khác nhau (ví dụ `IClubRepository.SearchAsync` lọc theo tên, `IEventRepository.SearchAsync` lọc thêm `clubId` và sắp xếp theo `StartTime`, `IRegistrationRepository` có `CountActiveByEventIdAsync` và `GetByEventAsync`). Dùng interface chuyên biệt giúp API của Domain rõ nghĩa, tránh lộ `IQueryable` ra ngoài Application và tránh tạo các hàm CRUD dư thừa cho entity không cần dùng.

2. **`IUnitOfWork` có cần thiết không khi `DbContext` đã là Unit of Work? Nêu một lý do giữ và một lý do bỏ.**
   - **Lý do giữ:** `IUnitOfWork` giữ ranh giới Clean Architecture sạch sẽ — lớp `EduHub.Application` chỉ phụ thuộc vào `EduHub.Domain`, không phải tham chiếu `Microsoft.EntityFrameworkCore` hay `EduHubDbContext`, đồng thời dễ mock `SaveChangesAsync` trong unit test (ví dụ kiểm tra hàm không gọi `SaveChangesAsync` khi vi phạm quy tắc nghiệp vụ).
   - **Lý do bỏ:** Nếu dự án đã chọn gắn chặt với EF Core ở tầng Application để tận dụng trực tiếp các tính năng như transaction, concurrency token hoặc `ExecuteUpdateAsync`, việc bọc `DbContext.SaveChangesAsync` qua `IUnitOfWork` tạo thêm một lớp trừu tượng mỏng gần như chỉ chuyển tiếp lời gọi.

## Hướng dẫn chạy và kiểm thử

Thực hiện từ thư mục `Chuong4`:

```powershell
cd Chuong4
docker compose up -d
dotnet build EduHub.sln
dotnet test EduHub.sln
dotnet run --project EduHub.API --urls http://localhost:5000
```

Nếu cổng `5432` đã bị chiếm, có thể đổi sang `5433` qua biến môi trường `DB_PORT=5433` và cập nhật connection string tương ứng. Truy cập Swagger UI tại `http://localhost:5000/swagger`.

## Kết quả build và kiểm thử thực tế

- `dotnet build Chuong4\EduHub.sln`: **Build succeeded** (`0 Warning(s)`, `0 Error(s)`).
- `dotnet test Chuong4\EduHub.sln`: **Passed!** — `Total: 6`, `Passed: 6`, `Failed: 0`, `Skipped: 0` (2 Domain tests + 4 Registration Moq unit tests).
- **Kiểm thử chạy thực tế với PostgreSQL 16 (`docker compose up -d`):** API tự động chạy migration `Init` và seed dữ liệu mẫu; `GET /api/clubs` (`totalCount = 3`), `GET /api/events` (`totalCount = 2`), `GET /api/reports/events` (2 dòng báo cáo Dapper) đều trả về `200 OK` và ghi log Serilog thành công.
