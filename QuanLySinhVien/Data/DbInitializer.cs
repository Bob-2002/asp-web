using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(QuanLySinhVienDbContext context)
    {
        // 1. Apply pending EF Core migrations to create/update schema
        await context.Database.MigrateAsync();

        // 2. Seed default accounts (Admin + Viewer) idempotently
        var passwordHasher = new PasswordHasher<User>();
        var usersAdded = false;

        if (!await context.Users.AnyAsync(u => u.Username == "admin"))
        {
            var admin = new User
            {
                Username = "admin",
                FullName = "Quản trị viên Hệ thống",
                Email = "admin@qlsv.edu.vn",
                Role = "Admin",
                CreatedAt = DateTime.UtcNow
            };
            admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@123");
            await context.Users.AddAsync(admin);
            usersAdded = true;
        }

        if (!await context.Users.AnyAsync(u => u.Username == "viewer"))
        {
            var viewer = new User
            {
                Username = "viewer",
                FullName = "Người dùng Xem",
                Email = "viewer@qlsv.edu.vn",
                Role = "Viewer",
                CreatedAt = DateTime.UtcNow
            };
            viewer.PasswordHash = passwordHasher.HashPassword(viewer, "Viewer@123");
            await context.Users.AddAsync(viewer);
            usersAdded = true;
        }

        if (usersAdded)
        {
            await context.SaveChangesAsync();
        }

        // 3. Check if academic data already seeded
        if (await context.Khoas.AnyAsync())
        {
            return;
        }

        // 4. Seed Khoa (Faculties) - 4 realistic faculties
        var khoaCNTT = new Khoa
        {
            MaKhoa = "CNTT",
            TenKhoa = "Khoa Công nghệ Thông tin",
            MoTa = "Đào tạo cử nhân, kỹ sư ngành Công nghệ phần mềm, Hệ thống thông tin, Mạng máy tính và Trí tuệ nhân tạo.",
            NgayThanhLap = new DateTime(2005, 8, 15),
            Email = "cntt@qlsv.edu.vn",
            SoDienThoai = "0243123456"
        };

        var khoaKTKD = new Khoa
        {
            MaKhoa = "KTKD",
            TenKhoa = "Khoa Kinh tế & Quản trị Kinh doanh",
            MoTa = "Đào tạo cử nhân ngành Quản trị kinh doanh, Tài chính - Ngân hàng, Kế toán và Logistics.",
            NgayThanhLap = new DateTime(2008, 3, 20),
            Email = "ktkd@qlsv.edu.vn",
            SoDienThoai = "0243234567"
        };

        var khoaNNVH = new Khoa
        {
            MaKhoa = "NNVH",
            TenKhoa = "Khoa Ngoại ngữ & Văn hóa Quốc tế",
            MoTa = "Đào tạo cử nhân Ngôn ngữ Anh, Ngôn ngữ Nhật, Ngôn ngữ Hàn và Biên - Phiên dịch ứng dụng.",
            NgayThanhLap = new DateTime(2012, 10, 10),
            Email = "nnvh@qlsv.edu.vn",
            SoDienThoai = "0243345678"
        };

        var khoaDTVT = new Khoa
        {
            MaKhoa = "DTVT",
            TenKhoa = "Khoa Điện tử - Viễn thông",
            MoTa = "Đào tạo kỹ sư ngành Điện tử viễn thông, Kỹ thuật IoT và Hệ thống nhúng.",
            NgayThanhLap = new DateTime(2007, 5, 25),
            Email = "dtvt@qlsv.edu.vn",
            SoDienThoai = "0243456789"
        };

        await context.Khoas.AddRangeAsync(khoaCNTT, khoaKTKD, khoaNNVH, khoaDTVT);
        await context.SaveChangesAsync();

        // 5. Seed Lop (Classes) - 5 realistic classes across faculties
        var lopCNTT1 = new Lop
        {
            MaLop = "CNTT-K20A",
            TenLop = "Công nghệ Thông tin K20A",
            KhoaId = khoaCNTT.Id,
            NienKhoa = "2022-2026",
            CoVanHocTap = "TS. Nguyễn Thanh Sơn"
        };

        var lopCNTT2 = new Lop
        {
            MaLop = "CNTT-K20B",
            TenLop = "Kỹ thuật Phần mềm K20B",
            KhoaId = khoaCNTT.Id,
            NienKhoa = "2022-2026",
            CoVanHocTap = "ThS. Trần Thị Mai"
        };

        var lopKTKD1 = new Lop
        {
            MaLop = "KTKD-K19A",
            TenLop = "Quản trị Kinh doanh K19A",
            KhoaId = khoaKTKD.Id,
            NienKhoa = "2021-2025",
            CoVanHocTap = "PGS.TS. Lê Quốc Hùng"
        };

        var lopKTKD2 = new Lop
        {
            MaLop = "KTKD-K20B",
            TenLop = "Tài chính Ngân hàng K20B",
            KhoaId = khoaKTKD.Id,
            NienKhoa = "2022-2026",
            CoVanHocTap = "ThS. Phạm Minh Tuấn"
        };

        var lopNN1 = new Lop
        {
            MaLop = "NN-K21A",
            TenLop = "Ngôn ngữ Anh K21A",
            KhoaId = khoaNNVH.Id,
            NienKhoa = "2023-2027",
            CoVanHocTap = "ThS. Hoàng Ngọc Lan"
        };

        await context.Lops.AddRangeAsync(lopCNTT1, lopCNTT2, lopKTKD1, lopKTKD2, lopNN1);
        await context.SaveChangesAsync();

        // 6. Seed SinhVien (Students) - 18 realistic students across all 5 grading tiers
        var sinhViens = new List<SinhVien>
        {
            // === Tier 1: Xuất sắc (GPA >= 9.0) ===
            new SinhVien
            {
                MaSV = "SV001",
                HoTen = "Nguyễn Văn An",
                NgaySinh = new DateTime(2004, 3, 15),
                GioiTinh = "Nam",
                Email = "an.nv@student.edu.vn",
                SoDienThoai = "0912345678",
                DiaChi = "Số 12 Chùa Láng, Đống Đa, Hà Nội",
                DiemTrungBinh = 9.35,
                LopId = lopCNTT1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV002",
                HoTen = "Trần Thị Bích",
                NgaySinh = new DateTime(2004, 7, 22),
                GioiTinh = "Nữ",
                Email = "bich.tt@student.edu.vn",
                SoDienThoai = "0923456789",
                DiaChi = "45 Lê Duẩn, Hải Châu, Đà Nẵng",
                DiemTrungBinh = 9.10,
                LopId = lopKTKD1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV003",
                HoTen = "Lê Hoàng Nam",
                NgaySinh = new DateTime(2003, 11, 5),
                GioiTinh = "Nam",
                Email = "nam.lh@student.edu.vn",
                SoDienThoai = "0934567890",
                DiaChi = "88 Nguyễn Thị Minh Khai, Quận 1, TP.HCM",
                DiemTrungBinh = 9.60,
                LopId = lopCNTT2.Id,
                NgayTao = DateTime.UtcNow
            },

            // === Tier 2: Giỏi (8.0 <= GPA < 9.0) ===
            new SinhVien
            {
                MaSV = "SV004",
                HoTen = "Phạm Minh Đức",
                NgaySinh = new DateTime(2004, 1, 18),
                GioiTinh = "Nam",
                Email = "duc.pm@student.edu.vn",
                SoDienThoai = "0945678901",
                DiaChi = "15 Cầu Giấy, Hà Nội",
                DiemTrungBinh = 8.75,
                LopId = lopCNTT1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV005",
                HoTen = "Vũ Thị Mai",
                NgaySinh = new DateTime(2004, 9, 30),
                GioiTinh = "Nữ",
                Email = "mai.vt@student.edu.vn",
                SoDienThoai = "0956789012",
                DiaChi = "62 Trần Phú, Nha Trang, Khánh Hòa",
                DiemTrungBinh = 8.40,
                LopId = lopNN1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV006",
                HoTen = "Hoàng Tuấn Kiệt",
                NgaySinh = new DateTime(2003, 5, 14),
                GioiTinh = "Nam",
                Email = "kiet.ht@student.edu.vn",
                SoDienThoai = "0967890123",
                DiaChi = "209 Cách Mạng Tháng 8, Quận 3, TP.HCM",
                DiemTrungBinh = 8.20,
                LopId = lopCNTT2.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV007",
                HoTen = "Đặng Ngọc Ánh",
                NgaySinh = new DateTime(2004, 12, 8),
                GioiTinh = "Nữ",
                Email = "anh.dn@student.edu.vn",
                SoDienThoai = "0978901234",
                DiaChi = "33 Quang Trung, Hà Đông, Hà Nội",
                DiemTrungBinh = 8.65,
                LopId = lopKTKD2.Id,
                NgayTao = DateTime.UtcNow
            },

            // === Tier 3: Khá (6.5 <= GPA < 8.0) ===
            new SinhVien
            {
                MaSV = "SV008",
                HoTen = "Bùi Quốc Bảo",
                NgaySinh = new DateTime(2004, 4, 25),
                GioiTinh = "Nam",
                Email = "bao.bq@student.edu.vn",
                SoDienThoai = "0989012345",
                DiaChi = "102 Hùng Vương, TP. Huế",
                DiemTrungBinh = 7.80,
                LopId = lopCNTT1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV009",
                HoTen = "Đỗ Hải Yến",
                NgaySinh = new DateTime(2003, 8, 19),
                GioiTinh = "Nữ",
                Email = "yen.dh@student.edu.vn",
                SoDienThoai = "0990123456",
                DiaChi = "74 Lạch Tray, Ngô Quyền, Hải Phòng",
                DiemTrungBinh = 7.45,
                LopId = lopKTKD1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV010",
                HoTen = "Ngô Trọng Hiếu",
                NgaySinh = new DateTime(2004, 2, 11),
                GioiTinh = "Nam",
                Email = "hieu.nt@student.edu.vn",
                SoDienThoai = "0901234567",
                DiaChi = "50 Điện Biên Phủ, Thanh Khê, Đà Nẵng",
                DiemTrungBinh = 6.90,
                LopId = lopCNTT2.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV011",
                HoTen = "Phan Thùy Linh",
                NgaySinh = new DateTime(2005, 6, 27),
                GioiTinh = "Nữ",
                Email = "linh.pt@student.edu.vn",
                SoDienThoai = "0913456789",
                DiaChi = "18 Hoàng Diệu, Ba Đình, Hà Nội",
                DiemTrungBinh = 7.20,
                LopId = lopNN1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV012",
                HoTen = "Dương Gia Huy",
                NgaySinh = new DateTime(2004, 10, 3),
                GioiTinh = "Nam",
                Email = "huy.dg@student.edu.vn",
                SoDienThoai = "0924567890",
                DiaChi = "91 Võ Văn Kiệt, Ninh Kiều, Cần Thơ",
                DiemTrungBinh = 6.60,
                LopId = lopKTKD2.Id,
                NgayTao = DateTime.UtcNow
            },

            // === Tier 4: Trung bình (5.0 <= GPA < 6.5) ===
            new SinhVien
            {
                MaSV = "SV013",
                HoTen = "Lý Khánh Vân",
                NgaySinh = new DateTime(2004, 3, 29),
                GioiTinh = "Nữ",
                Email = "van.lk@student.edu.vn",
                SoDienThoai = "0935678901",
                DiaChi = "25 Bà Triệu, Hoàn Kiếm, Hà Nội",
                DiemTrungBinh = 5.85,
                LopId = lopCNTT1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV014",
                HoTen = "Hồ Quốc Cường",
                NgaySinh = new DateTime(2003, 12, 15),
                GioiTinh = "Nam",
                Email = "cuong.hq@student.edu.vn",
                SoDienThoai = "0946789012",
                DiaChi = "144 Nguyễn Trãi, Thanh Xuân, Hà Nội",
                DiemTrungBinh = 5.40,
                LopId = lopKTKD1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV015",
                HoTen = "Trương Mỹ Duyên",
                NgaySinh = new DateTime(2005, 4, 10),
                GioiTinh = "Nữ",
                Email = "duyen.tm@student.edu.vn",
                SoDienThoai = "0957890123",
                DiaChi = "12 Nguyễn Văn Cừ, Long Biên, Hà Nội",
                DiemTrungBinh = 6.10,
                LopId = lopNN1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV016",
                HoTen = "Mai Bá Tùng",
                NgaySinh = new DateTime(2004, 7, 4),
                GioiTinh = "Nam",
                Email = "tung.mb@student.edu.vn",
                SoDienThoai = "0968901234",
                DiaChi = "38 Bạch Đằng, Tân Bình, TP.HCM",
                DiemTrungBinh = 5.15,
                LopId = lopCNTT2.Id,
                NgayTao = DateTime.UtcNow
            },

            // === Tier 5: Yếu (GPA < 5.0) ===
            new SinhVien
            {
                MaSV = "SV017",
                HoTen = "Đinh Công Tuấn",
                NgaySinh = new DateTime(2004, 5, 18),
                GioiTinh = "Nam",
                Email = "tuan.dc@student.edu.vn",
                SoDienThoai = "0979012345",
                DiaChi = "56 Giải Phóng, Hai Bà Trưng, Hà Nội",
                DiemTrungBinh = 4.20,
                LopId = lopCNTT1.Id,
                NgayTao = DateTime.UtcNow
            },
            new SinhVien
            {
                MaSV = "SV018",
                HoTen = "Chu Phương Thảo",
                NgaySinh = new DateTime(2003, 9, 21),
                GioiTinh = "Nữ",
                Email = "thao.cp@student.edu.vn",
                SoDienThoai = "0980123456",
                DiaChi = "79 Tô Hiệu, Lê Chân, Hải Phòng",
                DiemTrungBinh = 3.80,
                LopId = lopKTKD1.Id,
                NgayTao = DateTime.UtcNow
            }
        };

        await context.SinhViens.AddRangeAsync(sinhViens);
        await context.SaveChangesAsync();
    }
}
