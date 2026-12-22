# Kế Hoạch & Bàn Giao Công Việc Cho IDE — Dự Án `QuanLySinhVien` (Nhà Mới)

> **Vị trí dự án mới:** `C:\Users\Nhat\Desktop\2300321_ASP_Bùi_Hoàng_Nhật\QuanLySinhVien`  
> **Lưu ý quan trọng:** Thư mục gốc cũ `c:\Users\Nhat\Desktop\ASP\` giữ nguyên để bảo toàn bài tập các môn/bài thực hành khác. Toàn bộ công việc dưới đây **chỉ thực hiện trong thư mục mới** này.  
> *(File này tổng hợp toàn bộ nội dung từ `IDE_TASKS.md` cũ + lộ trình xử lý sau khi chuyển sang thư mục mới; file `IDE_TASKS.md` cũ trong thư mục mới có thể xóa ở Task 1 để tránh trùng lặp.)*

---

## Phần 1: Giải Pháp & Lộ Trình Tiếp Theo Sau Khi Chuyển Sang Nhà Mới

1. **Mở đúng Workspace mới trong IDE:**
   - Mở `C:\Users\Nhat\Desktop\2300321_ASP_Bùi_Hoàng_Nhật\QuanLySinhVien\QuanLySinhVien.sln` (không mở thư mục cũ `c:\Users\Nhat\Desktop\ASP`).
   - Đóng mọi tiến trình web đang chạy từ thư mục cũ (nếu có) trước khi chạy thử bản mới.
2. **Chạy kiểm tra nền (Baseline) trước khi sửa:**
   - Chạy `dotnet build` và `dotnet test` tại thư mục dự án mới để xác nhận bản copy hoạt động nguyên vẹn.
3. **Thực hiện nâng cấp theo 4 chặng:**
   - **Chặng 1 — P0 (Dọn rác & Bảo mật):** Xóa file lạc đề/file tạm ở bản mới (bản cũ vẫn còn nguyên nên không mất dữ liệu), chặn Logout bằng `GET`, ẩn mật khẩu mặc định ở Production, chống CSV Injection, sửa luồng upload/URL ảnh.
   - **Chặng 2 — P1 (Logic, EF Core Migrations & Validation):** Tạo EF Core Migrations thay `EnsureCreatedAsync()`, sửa cơ chế cập nhật `Edit`, bổ sung validation Model & `[NotMapped]`, sửa lỗi nhỏ ở `_Layout.cshtml` và `AvatarHelper.cs`.
   - **Chặng 3 — P2 (Hiệu năng & Kiến trúc):** Tối ưu query Dashboard, bổ sung phân quyền `Role`, tách tầng `Services/` + Form ViewModel cho `SinhVienController`.
   - **Chặng 4 — Đóng gói chuẩn nộp đồ án:**
     - Viết `README.md` ngắn gọn (cách chạy, tài khoản demo, công nghệ sử dụng).
     - Kiểm tra lại toàn bộ chức năng trên trình duyệt + chạy `dotnet test` pass 100%.
     - Trước khi nén file nộp giảng viên: xóa `bin/`, `obj/`, `.vs/`, `TestResults/`, và di chuyển/xóa file hướng dẫn nội bộ (`IDE_HANDOFF.md`) ra khỏi gói nộp nếu không muốn lộ prompt giao việc.

---

## Phần 2: Danh Sách Công Việc Chi Tiết Cho IDE

> **Nguyên tắc thực hiện cho IDE:**
> - Giữ nguyên các tính năng đang hoạt động tốt (Cookie Auth, CRUD Khoa/Lớp/SinhVien, Dashboard Chart.js, Filter + Phân trang, Export CSV UTF-8 BOM, Dark/Light mode).
> - Sau mỗi chặng (`P0`, `P1`, `P2`), chạy `dotnet build` và `dotnet test tests/QuanLySinhVien.Tests/QuanLySinhVien.Tests.csproj` để kiểm chứng toàn bộ test pass.

---

### Nhóm P0 — Dọn dẹp bản mới & Vá bảo mật (Làm trước)

#### Task 1: Dọn dẹp file lạc đề và file tạm trong bản mới
- **Vấn đề:** Do copy nguyên từ thư mục cũ sang, bản mới vẫn còn lẫn code bài tập môn Kiểm thử và các file scratch:
  - `Helpers/HinhTron.cs`
  - `tests/QuanLySinhVien.Tests/UnitTests/HinhTronTests.cs`
  - `challenger_auth_tests.ps1`
  - `challenger_scratch_test.db`
  - `check_lastlogin.py`
  - `QuanLySinhVien.db.bak`
  - `TestDb_e5a23934c2b04be088301c25f1a0d1f0.db`
  - `tests/QuanLySinhVien.Tests/TestResults/test_results.trx`
  - `IDE_TASKS.md` (đã gộp vào `IDE_HANDOFF.md` này)
- **Yêu cầu:**
  1. Kiểm tra không có code web nào tham chiếu `HinhTron`, sau đó xóa `Helpers/HinhTron.cs` và `tests/QuanLySinhVien.Tests/UnitTests/HinhTronTests.cs` ở bản mới.
  2. Xóa các file tạm/scratch và `IDE_TASKS.md` nêu trên trong bản mới.
  3. Tạo `.gitignore` (nếu chưa có) bỏ qua `bin/`, `obj/`, `.vs/`, `TestResults/`, `*.db-shm`, `*.db-wal`, `*.bak`, `TestDb_*.db`, `wwwroot/uploads/`.
- **Tiêu chí hoàn thành:** `dotnet build` và `dotnet test` pass; cấu trúc thư mục sạch chỉ còn đúng đồ án Quản lý Sinh viên.

#### Task 2: Chặn Logout bằng HTTP `GET` (Chống Logout CSRF)
- **Files liên quan:**
  - `Controllers/AccountController.cs` (method `LogoutGet` dòng 109–116)
  - `tests/QuanLySinhVien.Tests/IntegrationTests/AuthIntegrationTests.cs` (test `LogoutGet_RevokesAccess` dòng 213–230)
- **Vấn đề:** Cho phép `GET /Account/Logout` dễ bị tấn công Logout CSRF (chỉ cần nhúng `<img src="/Account/Logout">`).
- **Yêu cầu:**
  1. Xóa action `LogoutGet` (`[HttpGet] [ActionName("Logout")]`) trong `AccountController.cs`. Chỉ giữ `Logout()` dùng `[HttpPost]` và `[ValidateAntiForgeryToken]`.
  2. Kiểm tra toàn bộ `Views/` (`_Layout.cshtml`, `_Navbar.cshtml`, v.v.) đảm bảo nút Đăng xuất đều dùng `<form method="post">`.
  3. Cập nhật test `LogoutGet_RevokesAccess` trong `AuthIntegrationTests.cs` thành kiểm tra `GET /Account/Logout` **không** được phép đăng xuất (trả về `404 NotFound` hoặc `405 MethodNotAllowed`, và session vẫn còn hiệu lực).
- **Tiêu chí hoàn thành:** `POST /Account/Logout` hoạt động bình thường; `GET /Account/Logout` không còn đăng xuất được; toàn bộ `AuthIntegrationTests` pass.

#### Task 3: Ẩn thông tin tài khoản Admin mặc định khỏi giao diện Production
- **File:** `Views/Account/Login.cshtml` (dòng 63–69).
- **Vấn đề:** Đang render cứng `admin / Admin@123` trên màn hình đăng nhập ở mọi môi trường.
- **Yêu cầu:**
  1. Inject `IWebHostEnvironment` trong `Views/Account/Login.cshtml` (`@inject IWebHostEnvironment Env`) và chỉ hiển thị box thông tin tài khoản mặc định khi `Env.IsDevelopment()` là `true`.
  2. Bổ sung thông tin tài khoản demo vào `README.md` (tạo ở bước cuối).
- **Tiêu chí hoàn thành:** Môi trường `Production` không lộ mật khẩu trên UI; môi trường `Development` vẫn hiển thị bình thường (hoặc kiểm tra lại xem có integration test nào assert chuỗi đó trên Login không để điều chỉnh cho khớp).

#### Task 4: Chống CSV Injection (Formula Injection) khi xuất Excel CSV
- **File:** `Controllers/SinhVienController.cs` (method `EscapeCsv` dòng 211–218).
- **Vấn đề:** `EscapeCsv` chưa vô hiệu hóa chuỗi bắt đầu bằng `=`, `+`, `-`, `@`, `\t` — khi mở bằng Excel có thể kích hoạt công thức độc hại.
- **Yêu cầu:** Trong `EscapeCsv(string value)`, nếu giá trị bắt đầu bằng `=`, `+`, `-`, `@`, hoặc `\t`, thêm tiền tố `'` trước khi xử lý bọc dấu ngoặc kép CSV.
- **Tiêu chí hoàn thành:** Giá trị nguy hiểm (vd `=SUM(1,1)`, `@cmd`) được escape an toàn trong CSV xuất ra; có unit/integration test kiểm chứng.

#### Task 5: Sửa luồng Upload & Validate URL ảnh đại diện
- **Files:** `Controllers/SinhVienController.cs` (`Create`, `Edit`, `DeleteConfirmed`, `HandleAvatarUploadAsync`), `Views/SinhVien/Create.cshtml`, `Views/SinhVien/Edit.cshtml`.
- **Vấn đề:**
  1. Khi form `Create`/`Edit` bị lỗi validation (vd trùng `MaSV`), `HandleAvatarUploadAsync` vẫn ghi file ảnh vào `wwwroot/uploads/avatars/` gây rác ổ đĩa.
  2. Khi `Edit` đổi ảnh mới hoặc `DeleteConfirmed` xóa sinh viên, file ảnh upload cũ trong `wwwroot/uploads/avatars/` không được xóa.
  3. Trường `HinhAnh` nếu nhập URL tay chưa kiểm tra scheme (có thể nhập `javascript:...` hoặc chuỗi rác).
- **Yêu cầu:**
  1. Tách kiểm tra file (`ValidateAvatarFile`: phần mở rộng, dung lượng <= 2MB, kiểm tra header/magic bytes cơ bản của `.jpg`/`.png`/`.webp`) khỏi bước ghi file (`SaveAvatarFileAsync`). Chỉ lưu file xuống đĩa **sau khi** `ModelState.IsValid == true`.
  2. Validate giá trị `HinhAnh` nhập tay: chỉ chấp nhận đường dẫn bắt đầu bằng `/uploads/` hoặc URL tuyệt đối có scheme `http` / `https`.
  3. Khi cập nhật ảnh mới ở `Edit` hoặc xóa sinh viên ở `DeleteConfirmed`, nếu `HinhAnh` cũ nằm trong `/uploads/avatars/` thì xóa file cũ trên đĩa an toàn (tránh path traversal).
- **Tiêu chí hoàn thành:** Submit form lỗi không tạo file rác; đổi/xóa sinh viên dọn file cũ; `javascript:...` bị từ chối.

---

### Nhóm P1 — Sửa lỗi Logic, EF Core Migrations & Validation

#### Task 6: Chuyển từ `EnsureCreatedAsync()` sang EF Core Migrations
- **Files:**
  - `Data/DbInitializer.cs` (dòng 12)
  - `tests/QuanLySinhVien.Tests/Fixtures/CustomWebApplicationFactory.cs` (dòng 93–100)
- **Vấn đề:** `EnsureCreatedAsync()` không hỗ trợ nâng cấp schema DB khi sửa Model.
- **Lưu ý kỹ thuật rất quan trọng:** Trong `CustomWebApplicationFactory.ResetDatabaseAsync()` hiện đang gọi:
  `EnsureDeletedAsync()` -> `EnsureCreatedAsync()` -> `DbInitializer.InitializeAsync(context)`.
  Nếu `DbInitializer` chuyển sang gọi `MigrateAsync()`, thì việc `ResetDatabaseAsync()` gọi `EnsureCreatedAsync()` trước đó sẽ **gây lỗi xung đột** với `MigrateAsync()` (vì bảng đã tạo nhưng thiếu `__EFMigrationsHistory`).
- **Yêu cầu:**
  1. Tạo migration đầu tiên (`InitialCreate`) trong `Data/Migrations/` bằng EF Core CLI (`dotnet ef migrations add InitialCreate`).
  2. Đổi `EnsureCreatedAsync()` trong `DbInitializer.InitializeAsync` sang `await context.Database.MigrateAsync()`.
  3. Sửa `CustomWebApplicationFactory.ResetDatabaseAsync()` bỏ dòng `EnsureCreatedAsync()` (chỉ gọi `EnsureDeletedAsync()` rồi `DbInitializer.InitializeAsync(context)` để chạy `MigrateAsync()`).
  4. Kiểm tra tương thích với file `QuanLySinhVien.db` có sẵn (nếu `QuanLySinhVien.db` cũ được tạo bằng `EnsureCreatedAsync`, hoặc tạo lại DB sạch từ Migration + Seed khi khởi động hoặc đồng bộ `__EFMigrationsHistory`).
- **Tiêu chí hoàn thành:** Có thư mục `Migrations/`; xóa `QuanLySinhVien.db` và chạy `dotnet run` tự tạo DB + seed dữ liệu thành công; `dotnet test` pass 100%.

#### Task 7: Cập nhật dữ liệu an toàn trong `Edit` (không bind `NgayTao` / không ghi đè toàn bộ entity)
- **Files:**
  - `Controllers/SinhVienController.cs` (dòng 359–441)
  - `Controllers/KhoaController.cs` (dòng 109–152)
  - `Controllers/LopController.cs` (dòng 114–159)
- **Vấn đề:** `SinhVienController.Edit` đang bind `NgayTao` từ form và gọi `_context.Update(sinhVien)` toàn bộ entity — client có thể sửa hidden input `NgayTao`.
- **Yêu cầu:**
  1. Ở các action `Edit` (POST), query entity hiện có từ DB (`FindAsync(id)` / `FirstOrDefaultAsync`). Nếu `null` trả về `NotFound()`.
  2. Chỉ cập nhật các thuộc tính được phép sửa trên entity vừa load (không cho phép sửa `Id`, `NgayTao`).
  3. Giữ nguyên xử lý `DbUpdateConcurrencyException`.
- **Tiêu chí hoàn thành:** `NgayTao` không bị thay đổi khi POST `Edit`; mọi test CRUD của Khoa/Lớp/SinhVien đều pass.

#### Task 8: Bổ sung Validation nghiệp vụ cho Models & đồng bộ `[NotMapped]`
- **Files:** `Models/SinhVien.cs`, `Models/Khoa.cs`, `Models/Lop.cs`.
- **Vấn đề:**
  - `SinhVien.NgaySinh` chưa kiểm tra ngày hợp lệ (có thể nhập ngày ở tương lai hoặc tuổi không hợp lệ).
  - `SinhVien.GioiTinh` chưa ràng buộc danh sách giá trị hợp lệ (`Nam`, `Nữ`, `Khác`).
  - `Khoa.cs` (`SoLuongLop`, `SoLuongSinhVien`) và `Lop.cs` (`SoLuongSinhVien`, `DiemTrungBinhLop`) chưa gắn `[NotMapped]` đồng bộ với `SinhVien.cs`.
- **Yêu cầu:**
  1. Thêm validation cho `SinhVien.NgaySinh` (ví dụ từ 15 đến 100 tuổi so với hiện tại, không được ở tương lai) và `GioiTinh` (`[RegularExpression("^(Nam|Nữ|Khác)$", ...)]`).
  2. Gắn `[NotMapped]` cho các computed properties trong `Khoa.cs` và `Lop.cs`.
- **Tiêu chí hoàn thành:** Nhập ngày sinh tương lai / tuổi < 15 / giới tính sai sẽ báo lỗi ModelState rõ ràng.

#### Task 9: Sửa lỗi nhỏ ở Topbar Avatar & `AvatarHelper`
- **Files:**
  - `Views/Shared/_Layout.cshtml` (dòng 84)
  - `Helpers/AvatarHelper.cs` (dòng 49)
- **Yêu cầu:**
  1. Trong `_Layout.cshtml`, thay chữ `"AD"` hardcode trên topbar bằng `AvatarHelper.GetInitials(User.FindFirst(System.Security.Claims.ClaimTypes.GivenName)?.Value ?? User.Identity?.Name)`.
  2. Trong `AvatarHelper.GetColorHex`, thay `Math.Abs(hash) % Palette.Length` bằng `(uint)hash % (uint)Palette.Length` để tránh `OverflowException` khi `hash == int.MinValue`.

---

### Nhóm P2 — Tối ưu hiệu năng & Kiến trúc (Nâng điểm đồ án)

#### Task 10: Tối ưu truy vấn Dashboard trong `HomeController.Index`
- **File:** `Controllers/HomeController.cs` (dòng 23–122).
- **Vấn đề:** Gọi ~10 câu `CountAsync`/`AverageAsync` rời rạc và dùng `.Include(k => k.Lops).ThenInclude(l => l.SinhViens).ToListAsync()` tải toàn bộ sinh viên lên RAM chỉ để đếm.
- **Yêu cầu:**
  1. Tối ưu phần thống kê `FacultyStats` bằng projection `.Select(...)` trực tiếp trên `IQueryable<Khoa>` để SQL thực hiện `COUNT`.
  2. Gom phần tổng hợp điểm/học lực/giới tính trên `SinhViens` về ít truy vấn hơn (ví dụ 1–2 truy vấn projection/grouping).
- **Tiêu chí hoàn thành:** Số liệu Dashboard giữ nguyên chính xác; `DashboardControllerTests` và `DashboardIntegrationTests` pass 100%.

#### Task 11: Hoàn thiện phân quyền theo `Role` (`Admin` vs `User`)
- **Files:** `Data/DbInitializer.cs`, `Controllers/KhoaController.cs`, `Controllers/LopController.cs`, `Controllers/SinhVienController.cs`, `Views/`.
- **Vấn đề:** Đã có cột `Role` trong `User` và trang `Account/AccessDenied.cshtml` nhưng toàn bộ hệ thống mới dùng `[Authorize]`.
- **Yêu cầu:**
  1. Seed thêm 1 tài khoản mẫu role `"Viewer"` (hoặc `"User"`, chỉ có quyền xem) bên cạnh `"Admin"` trong `DbInitializer`.
  2. Gắn `[Authorize(Roles = "Admin")]` cho các action `Create`, `Edit`, `Delete` trên `KhoaController`, `LopController`, `SinhVienController`.
  3. Trên View (`Index`, `Details`, `_Layout`), ẩn các nút `Thêm`/`Sửa`/`Xóa` nếu `!User.IsInRole("Admin")`.
  4. Viết Integration Test kiểm chứng tài khoản thường truy cập `/SinhVien/Create` bị chuyển hướng sang `/Account/AccessDenied` (hoặc 403).

#### Task 12: Tách tầng `Services/` & Form ViewModel để giảm tải cho `SinhVienController`
- **Files:** `Controllers/SinhVienController.cs` (518 dòng), `Program.cs`, `ViewModels/`.
- **Yêu cầu:**
  1. Tạo thư mục `Services/`:
     - `ISinhVienService` / `SinhVienService` (lọc, phân trang, check trùng, CRUD).
     - `ICsvExportService` / `CsvExportService` (xuất CSV an toàn).
     - `IAvatarStorageService` / `AvatarStorageService` (validate, lưu, xóa ảnh đại diện).
  2. Tạo Form ViewModel (vd `SinhVienFormViewModel`, `LopFormViewModel`) chứa `SelectList` thay cho việc bind trực tiếp Entity và dùng `ModelState.Remove(...)` + `ViewBag`.
  3. Đăng ký DI (`AddScoped`) trong `Program.cs` và cập nhật unit/integration tests nếu constructor thay đổi.

---

## Phần 3: Prompt Mẫu Để Copy Giao Việc Cho IDE

Bạn có thể mở dự án ở `C:\Users\Nhat\Desktop\2300321_ASP_Bùi_Hoàng_Nhật\QuanLySinhVien` trong IDE và gửi prompt sau:

```text
Hãy đọc file @IDE_HANDOFF.md trong thư mục dự án mới này.
Trước tiên hãy chạy `dotnet build` và `dotnet test` để kiểm tra baseline.
Sau đó thực hiện lần lượt từng task từ Nhóm P0 đến Nhóm P1 (và hỏi tôi trước khi làm Nhóm P2 nếu cần).
Mỗi khi xong một nhóm task, hãy chạy lại `dotnet build` và `dotnet test`, báo cáo các file đã sửa và kết quả test thực tế.
```
