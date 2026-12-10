# Chương 3 — Clean Architecture và REST API cơ bản (EduHub)

- **Sinh viên:** Sơn Lê Lam
- **MSSV:** 0024418698
- **Môn học:** Phát triển phần mềm hướng đối tượng (`IN421107`)

## Mô tả

Xây dựng nền tảng **EduHub** theo kiến trúc Clean Architecture gồm 4 lớp và project kiểm thử đơn vị:

- `EduHub.Domain/`: Entity (`Club`, `Member`) và interface repository (`IClubRepository`, `IMemberRepository`), không phụ thuộc framework.
- `EduHub.Application/`: Các query/command handler cho từng use case (`GetClubsQueryHandler`, `GetClubByIdQueryHandler`, `CreateClubCommandHandler`, `DeleteClubCommandHandler`).
- `EduHub.Infrastructure/`: Repository lưu tạm trong bộ nhớ (`InMemoryClubRepository`, `InMemoryMemberRepository`).
- `EduHub.API/`: Cấu hình DI, Swagger/OpenAPI và `ClubsController` với 4 endpoint RESTful (`GET`, `GET/{id}`, `POST`, `DELETE`).
- `EduHub.Tests/`: Unit test lớp Application bằng xUnit và Moq.

## Nhiệm vụ đã hoàn thành

| Hạng mục | Tệp | Nội dung thực hiện |
|---|---|---|
| Repository CLB | `EduHub.Infrastructure/Repositories/InMemoryClubRepository.cs` | Hoàn thiện 5 phương thức (`GetAllAsync`, `GetByIdAsync`, `AddAsync`, `UpdateAsync`, `DeleteAsync`) với đồng bộ truy cập `lock` |
| Query danh sách | `EduHub.Application/Clubs/GetClubsQuery.cs` | Triển khai `GetClubsQueryHandler.HandleAsync` |
| Query theo Id | `EduHub.Application/Clubs/GetClubByIdQuery.cs` | Triển khai `GetClubByIdQueryHandler.HandleAsync` trả về `Club?` |
| Command tạo CLB | `EduHub.Application/Clubs/CreateClubCommand.cs` | Kiểm tra tên rỗng/khoảng trắng và độ dài tối đa 50 ký tự, tạo và lưu `Club` |
| Command xoá CLB | `EduHub.Application/Clubs/DeleteClubCommand.cs` | Triển khai `DeleteClubCommandHandler.HandleAsync` |
| DI & Swagger | `EduHub.API/Program.cs` | Đăng ký `IClubRepository`, `IMemberRepository`, 4 handler (`AddScoped`) và `SwaggerDoc("v1", Title = "EduHub API")` |
| REST API | `EduHub.API/Controllers/ClubsController.cs` | Hoàn thiện 4 endpoint (`200`, `201 Created`, `204 NoContent`, `400 BadRequest`, `404 NotFound`) |
| Unit Test thứ 5 | `EduHub.Tests/Clubs/GetClubByIdQueryTests.cs` | Bổ sung test `GetClubById_WhenExists_ReturnsClub` dùng Moq (giữ nguyên 4 test ban đầu) |

## Hướng dẫn chạy và kiểm thử

Thực hiện từ thư mục gốc repository:

```powershell
cd Chuong3
dotnet build EduHub.sln
dotnet test EduHub.sln
dotnet run --project EduHub.API
```

Khi chạy API ở môi trường `Development`, truy cập Swagger UI tại đường dẫn `/swagger`.

## Kết quả build và kiểm thử thực tế

- `dotnet build Chuong3\EduHub.sln`: **Build succeeded** (`0 Warning(s)`, `0 Error(s)`).
- `dotnet test Chuong3\EduHub.sln`: **Passed!** — `Total: 5`, `Passed: 5`, `Failed: 0`, `Skipped: 0`.
