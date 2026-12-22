# Hệ Thống Quản Lý Sinh Viên & Đào Tạo (`asp-web`)

Repository chứa đồ án môn **Lập trình Web ASP.NET Core MVC** (`QuanLySinhVien`).

---

## Nội dung repository

```text
asp-web/
└── QuanLySinhVien/         # Mã nguồn ứng dụng ASP.NET Core 10 MVC
    ├── Controllers/        # Home, Account, Khoa, Lop, SinhVien
    ├── Data/               # DbContext, DbInitializer, Migrations/
    ├── Helpers/            # AcademicGradeHelper, AvatarHelper, BirthDateRangeAttribute, PaginatedList
    ├── Models/             # Khoa, Lop, SinhVien, User
    ├── Services/           # Auth, AvatarStorage, CsvExport, CsvImport, Dashboard, Khoa, Lop, SinhVien
    ├── ViewModels/         # Dashboard, Login, Khoa, Lop, SinhVien, CsvImportResult
    ├── Views/              # Razor Views & Shared layouts
    ├── wwwroot/            # CSS, JS, Bootstrap, jQuery
    ├── tests/              # Unit Tests & Integration Tests (xUnit)
    └── README.md           # Tài liệu chi tiết của ứng dụng
```

Xem tài liệu chi tiết tại [QuanLySinhVien/README.md](QuanLySinhVien/README.md).

---

## Công nghệ sử dụng

- **Backend:** ASP.NET Core 10 MVC (.NET 10), C#
- **CSDL & ORM:** SQLite, Entity Framework Core 10 (Code-First Migrations)
- **Xác thực & Phân quyền:** Cookie Authentication, `PasswordHasher<User>`, Role-based Authorization (`Admin` / `Viewer`)
- **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons, Chart.js, Dark/Light mode
- **Kiểm thử:** xUnit, `WebApplicationFactory` (Unit Tests & Integration Tests)

---

## Tính năng chính

- **Đăng nhập & phân quyền:** `Admin` (toàn quyền CRUD) và `Viewer` (chỉ xem, lọc, xuất báo cáo).
- **Dashboard thống kê (Chart.js):** Tổng số Khoa/Lớp/Sinh viên, điểm TB, Học bổng (`GPA >= 8.5`), Cảnh báo học vụ (`GPA < 5.0`), phân loại học lực và Top 5 sinh viên xuất sắc.
- **Quản lý Khoa / Lớp / Sinh viên:** CRUD đầy đủ, kiểm tra ràng buộc khóa ngoại, tính điểm hệ 4/điểm chữ/xếp loại, tìm kiếm & lọc đa tiêu chí, sắp xếp, phân trang, upload ảnh đại diện và xuất/nhập CSV (UTF-8 BOM, chống CSV Injection).

---

## Tài khoản demo

| Vai trò | Tên đăng nhập | Mật khẩu | Quyền hạn |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin` | `Admin@123` | Toàn quyền xem, thêm, sửa, xóa, xuất CSV |
| **Viewer** | `viewer` | `Viewer@123` | Chỉ xem Dashboard, danh sách/chi tiết và xuất CSV |

> Dữ liệu mẫu (`4 Khoa`, `5 Lớp`, `18 Sinh viên`, `2 Tài khoản`) được tự động khởi tạo ở lần chạy đầu tiên.

---

## Cách chạy

### Yêu cầu
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Chạy ứng dụng
```powershell
cd QuanLySinhVien
dotnet restore
dotnet build
dotnet run
```

Truy cập `http://localhost:5153` (hoặc `https://localhost:7291` với profile `https`).

### Chạy kiểm thử tự động
```powershell
cd QuanLySinhVien
dotnet test tests/QuanLySinhVien.Tests/QuanLySinhVien.Tests.csproj
```
