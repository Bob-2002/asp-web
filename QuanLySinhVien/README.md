# Hệ Thống Quản Lý Sinh Viên & Đào Tạo (`QuanLySinhVien`)

Ứng dụng web quản lý đào tạo xây dựng bằng **ASP.NET Core 10 MVC** và **Entity Framework Core 10 (SQLite)**, hỗ trợ quản lý Khoa, Lớp học, Hồ sơ Sinh viên, bảng điều khiển thống kê trực quan và phân quyền người dùng.

---

## Công nghệ sử dụng

- **Backend:** ASP.NET Core 10 MVC (.NET 10), C#
- **CSDL & ORM:** SQLite, Entity Framework Core 10 (Code-First Migrations)
- **Xác thực & Phân quyền:** ASP.NET Core Cookie Authentication, `PasswordHasher<User>`, Role-based Authorization (`Admin` / `Viewer`)
- **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons, Chart.js, Dark/Light mode
- **Kiểm thử tự động:** xUnit, `WebApplicationFactory` (Unit Tests & Integration Tests)

---

## Tính năng chính

- **Xác thực & Phân quyền:**
  - Đăng nhập/Đăng xuất bằng Cookie Auth (`POST /Account/Logout` có chống CSRF).
  - Phân quyền rõ ràng giữa `Admin` (toàn quyền CRUD) và `Viewer` (chỉ xem, lọc, xuất báo cáo).
- **Dashboard phân tích (Chart.js):**
  - Thống kê tổng số Khoa, Lớp, Sinh viên, Điểm TB toàn trường, diện Học bổng (`GPA >= 8.5`), Cảnh báo học vụ (`GPA < 5.0`), phân bố giới tính, biểu đồ phân loại học lực, thống kê theo Khoa và Top 5 sinh viên xuất sắc.
- **Quản lý Khoa / Lớp / Sinh viên:**
  - Đầy đủ CRUD, kiểm tra ràng buộc khóa ngoại (chặn xóa Khoa còn Lớp, Lớp còn Sinh viên) và trùng mã/email.
  - Tự động tính điểm hệ 4, điểm chữ và xếp loại học lực (`Xuất sắc`, `Giỏi`, `Khá`, `Trung bình`, `Yếu`).
  - Tìm kiếm, lọc đa tiêu chí (Khoa, Lớp cascading, Học lực/Học bổng/Cảnh báo), sắp xếp và phân trang.
  - Upload ảnh đại diện (kiểm tra định dạng, dung lượng `<= 2MB`, magic bytes, tự dọn ảnh cũ khi cập nhật/xóa) hoặc dán URL `http`/`https`.
  - Xuất danh sách sinh viên ra file CSV chuẩn UTF-8 BOM (mở tiếng Việt không lỗi trên Excel) và chống CSV Injection.

---

## Tài khoản demo

Khi chạy ứng dụng lần đầu, hệ thống tự động chạy EF Core Migrations và khởi tạo dữ liệu mẫu (`4 Khoa`, `5 Lớp`, `18 Sinh viên`, `2 Tài khoản`):

| Vai trò | Tên đăng nhập | Mật khẩu | Quyền hạn |
| :--- | :--- | :--- | :--- |
| **Quản trị viên (`Admin`)** | `admin` | `Admin@123` | Toàn quyền xem, thêm, sửa, xóa, xuất CSV |
| **Người dùng xem (`Viewer`)** | `viewer` | `Viewer@123` | Chỉ xem Dashboard, danh sách/chi tiết và xuất CSV |

> **Lưu ý:** Box gợi ý tài khoản trên trang đăng nhập chỉ hiển thị ở môi trường `Development` và tự động ẩn khi chạy ở `Production`.

---

## Yêu cầu & Cách chạy

### Yêu cầu môi trường
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Chạy ứng dụng
Mở terminal tại thư mục `QuanLySinhVien`:

```powershell
dotnet restore
dotnet build
dotnet run
```

Sau đó truy cập trình duyệt tại:
- `http://localhost:5153` (hoặc `https://localhost:7291` với profile `https`)

> Cơ sở dữ liệu `QuanLySinhVien.db` sẽ tự động được tạo và seed dữ liệu từ `Data/Migrations/` nếu chưa tồn tại.

### Chạy bộ kiểm thử tự động

```powershell
dotnet test tests/QuanLySinhVien.Tests/QuanLySinhVien.Tests.csproj
```

---

## Cấu trúc thư mục chính

```text
QuanLySinhVien/
├── Controllers/        # Home, Account, Khoa, Lop, SinhVien controllers
├── Data/               # DbContext, DbInitializer, Migrations/
├── Helpers/            # AcademicGradeHelper, AvatarHelper, BirthDateRangeAttribute, PaginatedList
├── Models/             # Entity models (Khoa, Lop, SinhVien, User)
├── Services/           # SinhVienService, CsvExportService, AvatarStorageService
├── ViewModels/         # DashboardViewModel, LoginViewModel, SinhVienFormViewModel, LopFormViewModel...
├── Views/              # Razor Views & Shared layouts
├── wwwroot/            # CSS, JS, thư viện Bootstrap & thư mục uploads/
└── tests/              # Bộ Unit Tests & Integration Tests (xUnit)
```
