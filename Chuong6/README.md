# EduHub Ch06 — Đáp án mẫu (dành cho giảng viên)

![CI](https://github.com/OWNER/REPO/actions/workflows/ci.yml/badge.svg)

Đáp án mẫu cho Bài tập Ch06 — Testing, Docker và CI/CD: EduHub Production-Ready. Dùng để demo trên lớp, không phát cho sinh viên. Khi đưa lên GitHub, thay `OWNER/REPO` trong huy hiệu bằng repo thật.

## Chạy nhanh

```bash
# 1. Test + coverage (44 test, khoảng 76% dòng code)
dotnet test EduHub.sln --collect:"XPlat Code Coverage" --results-directory ./coverage

# 2. Chạy API trực tiếp (không có connection string thì dùng EF Core in-memory)
export JwtSettings__Secret="chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef"
dotnet run --project EduHub.API --urls http://localhost:5099

# 3. Chạy cả hệ thống bằng Docker (API + PostgreSQL)
cp .env.example .env
docker compose up -d --build
curl http://localhost:8080/healthz
# Swagger: http://localhost:8080/swagger
```

Tài khoản mẫu (DbSeeder): `admin@eduhub.local / Admin@123` (Admin), `member@eduhub.local / Member@123` (Member),
`organizer@eduhub.local / Organizer@123` (Member có claim `qr.issue`). Kịch bản curl: `./demo.sh http://localhost:8080`.

## Cấu trúc

Ch06 kế thừa nguyên Ch05 (JWT access + refresh, Argon2id, ASP.NET Core Identity, policy, QR check-in, rate limiting) và thêm phần Production-Ready.
Người dùng là `AppUser` (Identity, vai trò `Admin`/`Member`); `Registration.MemberId` là Id của người dùng đó. Không có entity `Member` riêng.

- `EduHub.Domain`: entity (Club, Event, Registration, CheckIn, RefreshToken) và interface repository (`Interfaces/`)
- `EduHub.Application`: handler Club, Event, Registration (mới ở Ch06), cộng Auth và CheckIn của Ch05
- `EduHub.Infrastructure`: EF Core (Npgsql hoặc InMemory), Identity, repository, JWT, Argon2id, QR
- `EduHub.API`: controller, `/healthz`, Swagger, `Dockerfile` (multi-stage Alpine)
- `EduHub.Tests`: unit test (xUnit + Moq + FluentAssertions) và integration test (`WebApplicationFactory`, đăng nhập bằng tài khoản mẫu)
- `docker-compose.yml`: api + postgres, biến môi trường (mật khẩu DB, khoá JWT) từ `.env`, healthcheck cho cả hai
- `.github/workflows/ci.yml`: build-test, rồi push-image lên ghcr.io (chỉ khi push vào main)

## Endpoint

| Method | Đường dẫn | Quyền |
|---|---|---|
| GET | `/healthz` | công khai (200) |
| POST | `/api/auth/register`, `/login`, `/refresh`, `/logout` | xem README Ch05 |
| GET | `/api/clubs`, `/api/clubs/{id}`, `/api/events` | đăng nhập (thiếu token: 401; không có id: 404) |
| POST/DELETE | `/api/clubs`, DELETE `/api/events/{id}` | `AdminOnly` (Member: 403; tên CLB rỗng: 400) |
| POST | `/api/events/{id}/register` | đăng nhập (409 nếu trùng hoặc hết chỗ) |
| POST | `/api/events/{id}/generate-qr`, `/checkin` | xem README Ch05 |

## Ghi chú cho giảng viên

- Quy ước tên test: `[Method]_[Scenario]_[Expected]`.
- Integration test không cần PostgreSQL: không đặt connection string thì API tự dùng in-memory; khoá JWT truyền bằng `UseSetting`. Đăng nhập một lần cho cả lớp test vì `/api/auth/login` bị rate limit 10 lần/phút.
- Chưa kiểm chứng trên máy soạn: `docker build`, `docker compose up` và workflow GitHub Actions (cần Docker và GitHub). Đã chạy thật: `dotnet build` và `dotnet test`.
