# EduHub Chương 6 — Testing, Docker và CI/CD (Production-Ready)

![CI](https://github.com/LeeLamm12/IN421107-PhatTrienPhanMemHuongDoiTuong/actions/workflows/ci.yml/badge.svg)

- **Sinh viên:** Sơn Lê Lam
- **MSSV:** 0024418442
- **Môn học:** Phát triển phần mềm hướng đối tượng (`IN421107`)

## Mô tả

Kế thừa EduHub của Chương 5 (JWT, Argon2id, Identity, QR check-in) và bổ sung phần Production-Ready.

| Nhiệm vụ | Nội dung đã làm |
|---|---|
| 1. Unit test | Test cho `CreateClubCommand`, `CreateEventCommand`, check-in và `RegisterForEvent` bằng xUnit, Moq, FluentAssertions; quy ước tên `[Method]_[Scenario]_[Expected]`; coverage trên 50% |
| 2. Integration test | `ClubsApiTests` dùng `WebApplicationFactory`: GET `/api/clubs` (200), POST `/api/clubs` (201), GET id không tồn tại (404), đăng nhập bằng tài khoản mẫu, chạy trên EF Core in-memory |
| 3. Dockerfile | Multi-stage: build bằng SDK Alpine, chạy bằng ASP.NET Alpine |
| 4. Docker Compose | `api` + `postgres`, biến môi trường đọc từ `.env`, healthcheck cho cả hai |
| 5. GitHub Actions | `.github/workflows/ci.yml` ở thư mục gốc repo: job `build-test` (restore, build, test, coverage), job `push-image` (đẩy image lên ghcr.io, chỉ khi push vào `main` và test đạt); huy hiệu CI ở đầu README |

## Chạy

```bash
# Test + coverage
dotnet test EduHub.sln --collect:"XPlat Code Coverage" --results-directory ./coverage

# Chạy API trực tiếp (không có connection string thì dùng EF Core in-memory)
export JwtSettings__Secret="chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef"
dotnet run --project EduHub.API --urls http://localhost:5099

# Chạy cả hệ thống bằng Docker (API + PostgreSQL)
cp .env.example .env
docker compose up -d --build
curl http://localhost:8080/healthz
```

Tài khoản mẫu: `admin@eduhub.local / Admin@123` (Admin), `member@eduhub.local / Member@123` (Member),
`organizer@eduhub.local / Organizer@123` (Member có claim `qr.issue`).
Không commit file `.env` thật; chỉ commit `.env.example`.

## Endpoint chính

| Method | Đường dẫn | Quyền |
|---|---|---|
| GET | `/healthz` | công khai |
| POST | `/api/auth/register`, `/login`, `/refresh`, `/logout` | như Chương 5 |
| GET | `/api/clubs`, `/api/clubs/{id}`, `/api/events` | đăng nhập (401 nếu thiếu token, 404 nếu không có id) |
| POST, DELETE | `/api/clubs`, DELETE `/api/events/{id}` | `AdminOnly` |
| POST | `/api/events/{id}/register` | đăng nhập (409 nếu trùng hoặc hết chỗ) |
| POST | `/api/events/{id}/generate-qr`, `/checkin` | như Chương 5 |
