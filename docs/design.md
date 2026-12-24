# TaskFlow – Thiết kế (phần 1–3)

## 1. Kiến trúc thư mục

```
TaskFlow/
├── Backend/
│   └── TaskFlow.Api/
│       ├── Common/           AppException, AppClock, MonthRange
│       ├── Controllers/      Auth, Tasks, Transactions, Dashboard
│       ├── Services/         Interfaces/ + nghiệp vụ, JwtTokenService
│       ├── Repositories/     Interfaces/ + truy vấn EF Core
│       ├── Entities/         User, TaskItem, Transaction, Enums
│       ├── DTOs/             Auth/, Tasks/, Transactions/, Dashboard/
│       ├── Data/             AppDbContext
│       ├── Middleware/       ExceptionHandlingMiddleware
│       ├── Extensions/       ClaimsPrincipalExtensions (lấy UserId)
│       ├── Program.cs
│       ├── appsettings.json  (không chứa secret)
│       └── TaskFlow.Api.csproj
├── Frontend/
│   ├── index.html
│   ├── css/style.css
│   └── js/app.js
├── database/init.sql
├── docs/design.md
├── .gitignore
└── README.md
```

Luồng xử lý: `Controller → Service → Repository → DbContext → SQL Server`

- Controller chỉ nhận request và trả response. Service chứa nghiệp vụ. Repository chỉ truy vấn dữ liệu.
- Entity công việc tên `TaskItem` (map vào bảng `Tasks`) để không trùng `System.Threading.Tasks.Task`.
- Mọi truy vấn lọc theo `UserId` lấy từ JWT, không nhận từ client. Bản ghi của người khác trả 404.

## 2. Cơ sở dữ liệu

`Users 1 ── n Tasks`, `Users 1 ── n Transactions` (xóa user thì xóa dữ liệu con).

### Users
| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INT IDENTITY | PK |
| FullName | NVARCHAR(100) | NOT NULL |
| Email | NVARCHAR(256) | NOT NULL, UNIQUE |
| PasswordHash | VARCHAR(100) | NOT NULL (BCrypt) |
| CreatedAt | DATETIME2(0) | mặc định giờ UTC |

### Tasks
| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INT IDENTITY | PK |
| UserId | INT | FK → Users.Id |
| Title | NVARCHAR(200) | NOT NULL |
| Description | NVARCHAR(1000) | NULL |
| Status | VARCHAR(20) | Todo, InProgress, Done |
| Priority | VARCHAR(10) | Low, Medium, High |
| DueDate | DATE | NULL |
| CompletedAt | DATETIME2(0) | NULL |
| CreatedAt, UpdatedAt | DATETIME2(0) | mặc định giờ UTC |

### Transactions
| Cột | Kiểu | Ràng buộc |
|---|---|---|
| Id | INT IDENTITY | PK |
| UserId | INT | FK → Users.Id |
| Type | VARCHAR(10) | Income, Expense |
| Category | VARCHAR(30) | phải khớp với Type |
| Amount | DECIMAL(18,2) | > 0 |
| Note | NVARCHAR(500) | NULL |
| TransactionDate | DATE | NOT NULL |
| CreatedAt, UpdatedAt | DATETIME2(0) | mặc định giờ UTC |

Danh mục lưu bằng mã, giao diện hiển thị tiếng Việt:
- Chi: Food (Ăn uống), Transport (Di chuyển), Study (Học tập), Housing (Nhà ở), Entertainment (Giải trí), Shopping (Mua sắm), Health (Sức khỏe), OtherExpense (Khác)
- Thu: Salary (Lương), PartTime (Làm thêm), Allowance (Trợ cấp), OtherIncome (Khác)

## 3. REST API

Base URL: `http://localhost:5080/api`

**Xác thực:** JWT nằm trong cookie `HttpOnly`, `SameSite=Lax`, `Secure` (khi chạy HTTPS). JavaScript không đọc được token. Frontend gọi `fetch(url, { credentials: 'include' })`. CORS chỉ cho phép đúng origin của frontend và bật `AllowCredentials`. Khi chạy local, dùng `localhost` cho cả hai phía (không trộn với `127.0.0.1`).

| Method | URL | Chức năng | Thành công |
|---|---|---|---|
| POST | /auth/register | Đăng ký | 201 |
| POST | /auth/login | Đăng nhập, set cookie | 200 |
| POST | /auth/logout | Xóa cookie | 204 |
| GET | /auth/me | Người dùng hiện tại | 200 |
| GET | /tasks?status=&priority=&keyword=&page=1&pageSize=20 | Danh sách, lọc, tìm | 200 |
| GET | /tasks/{id} | Chi tiết | 200 |
| POST | /tasks | Thêm | 201 |
| PUT | /tasks/{id} | Sửa | 200 |
| PATCH | /tasks/{id}/status | Đổi trạng thái / hoàn thành | 200 |
| DELETE | /tasks/{id} | Xóa | 204 |
| GET | /transactions?month=2026-12&type=&category=&page=1&pageSize=20 | Danh sách theo tháng | 200 |
| GET | /transactions/summary?month=2026-12 | Số dư, tổng thu, tổng chi | 200 |
| GET | /transactions/{id} | Chi tiết | 200 |
| POST | /transactions | Thêm | 201 |
| PUT | /transactions/{id} | Sửa | 200 |
| DELETE | /transactions/{id} | Xóa | 204 |
| GET | /dashboard?month=2026-12 | Thẻ thống kê + dữ liệu biểu đồ | 200 |

Trừ `register`, `login`, `logout`, mọi endpoint yêu cầu đăng nhập.

### Đăng ký
`POST /auth/register`
```json
{ "fullName": "Nguyễn Văn A", "email": "a@example.com", "password": "MatKhau@123" }
```
`201`
```json
{ "id": 2, "fullName": "Nguyễn Văn A", "email": "a@example.com" }
```
Mật khẩu từ 8 ký tự, có chữ và số, tối đa 72 byte (giới hạn của BCrypt). Email trùng trả `409`.

### Đăng nhập
`POST /auth/login`
```json
{ "email": "demo@example.com", "password": "Demo@123456" }
```
`200` kèm header `Set-Cookie: taskflow_token=...; HttpOnly; SameSite=Lax`
```json
{ "id": 1, "fullName": "Người dùng Demo", "email": "demo@example.com" }
```
`GET /auth/me` trả cùng cấu trúc. `logout` không có body.

### Công việc
`POST /tasks` và `PUT /tasks/{id}`
```json
{ "title": "Ôn phỏng vấn", "description": "OOP, SQL", "status": "Todo", "priority": "High", "dueDate": "2026-12-28" }
```
`201` / `200` (cũng là kết quả của `GET /tasks/{id}`)
```json
{ "id": 9, "title": "Ôn phỏng vấn", "description": "OOP, SQL", "status": "Todo", "priority": "High",
  "dueDate": "2026-12-28", "isOverdue": false, "completedAt": null }
```
`GET /tasks?status=Todo&keyword=ôn`
```json
{ "items": [ { "id": 9, "title": "Ôn phỏng vấn", "description": "OOP, SQL", "status": "Todo",
  "priority": "High", "dueDate": "2026-12-28", "isOverdue": false, "completedAt": null } ],
  "page": 1, "pageSize": 20, "totalItems": 1 }
```
`PATCH /tasks/9/status`, trả về công việc sau cập nhật:
```json
{ "status": "Done" }
```

### Thu/Chi
`POST /transactions` và `PUT /transactions/{id}`
```json
{ "type": "Expense", "category": "Food", "amount": 45000, "note": "Cà phê", "transactionDate": "2026-12-24" }
```
`201` / `200`
```json
{ "id": 18, "type": "Expense", "category": "Food", "amount": 45000, "note": "Cà phê", "transactionDate": "2026-12-24" }
```
`GET /transactions` trả `{ "items": [...], "page": 1, "pageSize": 20, "totalItems": 12 }`.

`GET /transactions/summary?month=2026-12` (số liệu của dữ liệu mẫu)
```json
{ "month": "2026-12", "income": 7500000, "expense": 3459000, "monthNet": 4041000, "totalBalance": 6791000 }
```

### Dashboard
`GET /dashboard?month=2026-12`
```json
{
  "completedTasks": 3,
  "overdueTasks": 2,
  "monthExpense": 3459000,
  "expenseByCategory": [
    { "category": "Housing", "amount": 1800000 },
    { "category": "Study", "amount": 649000 },
    { "category": "Food", "amount": 430000 },
    { "category": "Shopping", "amount": 350000 },
    { "category": "Entertainment", "amount": 120000 },
    { "category": "Transport", "amount": 110000 }
  ]
}
```
Quá hạn = `dueDate` trước hôm nay (giờ Việt Nam) và chưa `Done`.

### Lỗi (chuẩn ProblemDetails)
```json
{ "title": "Dữ liệu không hợp lệ", "status": 400, "errors": { "amount": ["Số tiền phải lớn hơn 0"] } }
```
Các mã dùng: `400` dữ liệu sai, `401` chưa đăng nhập hoặc sai mật khẩu, `404` không tìm thấy, `409` trùng email, `429` đăng nhập quá nhiều lần, `500` lỗi hệ thống.
