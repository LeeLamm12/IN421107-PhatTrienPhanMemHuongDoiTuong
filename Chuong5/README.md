# Chương 5 — Authentication và Security: JWT + QR Check-in (EduHub)

- **Sinh viên:** Sơn Lê Lam
- **MSSV:** 0024418698
- **Môn học:** Phát triển phần mềm hướng đối tượng (`IN421107`)

## Mô tả

Bổ sung xác thực và phân quyền cho EduHub (4 lớp Domain, Application, Infrastructure, API và project `EduHub.Tests`).

| Nhiệm vụ | Nội dung đã làm |
|---|---|
| 1. Argon2id | Băm mật khẩu Argon2id (64 MB, 4 vòng lặp, 2 luồng, salt 16 byte); `IdentityArgon2Hasher` cắm vào Identity thay cho PBKDF2 mặc định |
| 2. JWT access + refresh | Đăng nhập, làm mới, đăng xuất; access token sống 1 giờ; refresh token ngẫu nhiên 32 byte, DB chỉ lưu SHA-256, xoay vòng mỗi lần làm mới, phát hiện dùng lại token đã thu hồi thì thu hồi toàn bộ |
| 3. Identity, role, claim, Policy | Vai trò Admin/Member; policy `AdminOnly` và `CanIssueQr` (Admin hoặc claim `permission = qr.issue`) |
| 4. QR check-in | QR payload `base64url(json{eventId,issuedAt}).base64url(HMAC-SHA256)`, hạn 15 phút, kiểm tra chữ ký, hạn dùng và `eventId` khớp URL; chống check-in trùng |
| 5. CORS, HTTPS, secret | CORS giới hạn origin, HSTS và chuyển hướng HTTPS ngoài Development, secret JWT lấy từ user-secrets hoặc biến môi trường (không commit secret thật) |
| 6. Test | Unit test cho đăng nhập, refresh token, QR token và check-in (xUnit, Moq, đồng hồ giả `ManualClock`) |

## Chạy

```bash
docker compose up -d postgres
dotnet user-secrets set "JwtSettings:Secret" "chuoi-ngau-nhien-it-nhat-32-ky-tu-abcdef" --project EduHub.API
dotnet build EduHub.sln
dotnet test EduHub.sln
dotnet run --project EduHub.API          # mở /swagger
```

Có thể thay user-secrets bằng biến môi trường `JwtSettings__Secret` (xem `.env.example`).
Secret ngắn hơn 32 byte thì API từ chối khởi động.

Tài khoản mẫu: `admin@eduhub.local / Admin@123` (Admin), `member@eduhub.local / Member@123` (Member),
`organizer@eduhub.local / Organizer@123` (Member có claim `permission = qr.issue`).

## Endpoint

| Method | URL | Quyền |
|---|---|---|
| POST | `/api/auth/register` | công khai |
| POST | `/api/auth/login` | công khai, trả `{accessToken, refreshToken, expiresIn, tokenType}` |
| POST | `/api/auth/refresh` | công khai (cần refresh token), token cũ bị thu hồi |
| POST | `/api/auth/logout` | thu hồi refresh token (204) |
| GET | `/api/auth/me` | đăng nhập |
| GET | `/api/clubs`, `/api/events` | đăng nhập (thiếu token: 401) |
| POST, DELETE | `/api/clubs`, DELETE `/api/events/{id}` | `AdminOnly` (Member: 403) |
| POST | `/api/events/{id}/generate-qr` | `CanIssueQr` |
| POST | `/api/events/{id}/checkin` | đăng nhập; 400 QR sai hoặc hết hạn, 403 chưa đăng ký, 409 trùng |

## Ghi chú bảo mật

- Đăng nhập sai email hay sai mật khẩu đều trả 401 cùng thông điệp, không lộ email nào tồn tại.
- `MapInboundClaims = false` và `RoleClaimType = "role"` để claim `sub` và vai trò không bị đổi tên.
- Rate limiting: 10 lần/phút cho nhóm auth, 20 lần/phút cho check-in.
- Refresh token trả trong body JSON nên không cần chống CSRF. Nếu chuyển sang cookie HttpOnly thì phải thêm `SameSite` và chống CSRF.
