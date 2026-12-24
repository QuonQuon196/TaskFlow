# TaskFlow – Quản lý Công việc & Chi tiêu cá nhân

Ứng dụng web mobile-first giúp quản lý công việc hằng ngày và theo dõi thu chi trên cùng một nơi.

## Tính năng
- Đăng ký, đăng nhập, đăng xuất; kiểm tra dữ liệu nhập ở cả client và server
- Quản lý công việc theo trạng thái (Cần làm / Đang làm / Hoàn thành), mức ưu tiên, hạn chót; tìm kiếm và lọc
- Ghi nhận thu chi theo danh mục, xem số dư và tổng thu chi theo tháng
- Dashboard: task đã xong, task trễ hạn, chi trong tháng, biểu đồ chi tiêu theo danh mục
- Thanh điều hướng dưới trên điện thoại, bố cục nhiều cột trên máy tính

## Công nghệ
| Phần | Công nghệ |
|---|---|
| Frontend | HTML5, CSS3, TailwindCSS (CDN), JavaScript thuần, Fetch API, Chart.js |
| Backend | ASP.NET Core Web API (.NET 8), Entity Framework Core, Dependency Injection |
| Database | SQL Server |
| Bảo mật | JWT trong cookie HttpOnly, BCrypt |

## Kiến trúc
`Controller → Service → Repository → EF Core → SQL Server`

```
Backend/TaskFlow.Api/   API
Frontend/               Giao diện (được API phục vụ)
database/init.sql       Tạo bảng và dữ liệu mẫu
docs/design.md          Thiết kế CSDL và danh sách API
```

Điểm đáng chú ý:
- Mọi truy vấn lọc theo người dùng lấy từ JWT, không nhận `userId` từ client
- Token nằm trong cookie HttpOnly nên JavaScript không đọc được
- Giới hạn số lần đăng nhập/đăng ký (10 request/phút/IP)
- Lỗi trả về theo chuẩn ProblemDetails

## Chạy local
Yêu cầu: .NET 8 SDK, SQL Server.

1. Tạo database và dữ liệu mẫu (tại thư mục gốc):
   ```powershell
   sqlcmd -S localhost -E -C -f 65001 -i database/init.sql
   ```
2. Nếu SQL Server không phải instance mặc định, sửa `ConnectionStrings:Default` trong `Backend/TaskFlow.Api/appsettings.json`.
3. Tạo khóa ký JWT (không lưu trong mã nguồn) và chạy:
   ```powershell
   cd Backend/TaskFlow.Api
   dotnet user-secrets set "Jwt:Key" "$([guid]::NewGuid().ToString('N'))$([guid]::NewGuid().ToString('N'))"
   dotnet run
   ```
4. Mở http://localhost:5080 (Swagger: http://localhost:5080/swagger).

## Tài khoản demo
| Email | Mật khẩu |
|---|---|
| demo@example.com | Demo@123456 |

Chỉ dùng để chạy thử trên máy local.

## Hạn chế và hướng phát triển
- Đăng xuất chỉ xóa cookie; token cũ còn hiệu lực đến khi hết hạn (120 phút). Có thể thêm refresh token và thu hồi.
- Tailwind đang dùng bản CDN, phù hợp để demo; khi triển khai thật nên build CSS.
- .NET 8 đã hết hỗ trợ từ 11/2026; bước tiếp theo là nâng lên .NET 10.
- Chưa có unit test và CI.
