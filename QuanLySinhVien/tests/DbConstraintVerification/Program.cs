using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Data;
using QuanLySinhVien.Models;

namespace DbConstraintVerification;

class Program
{
    static async Task<int> Main(string[] args)
    {
        Console.WriteLine("================================================================================");
        Console.WriteLine("STARTING EMPIRICAL VERIFICATION OF SQLITE DATABASE & CONSTRAINTS (Milestone 1)");
        Console.WriteLine("================================================================================");

        string dbPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "QuanLySinhVien.db"));
        Console.WriteLine($"Target SQLite DB Path: {dbPath}");

        int failedTests = 0;
        int passedTests = 0;

        void Assert(bool condition, string testName, string details = "")
        {
            if (condition)
            {
                passedTests++;
                Console.WriteLine($"[PASS] {testName} {(string.IsNullOrEmpty(details) ? "" : "— " + details)}");
            }
            else
            {
                failedTests++;
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[FAIL] {testName} — {details}");
                Console.ResetColor();
            }
        }

        // ============================================================================
        // 1. PHYSICAL FILE & SCHEMA VERIFICATION ON LIVE QuanLySinhVien.db
        // ============================================================================
        Console.WriteLine("\n--- SECTION 1: LIVE DATABASE FILE & TABLES VERIFICATION ---");

        Assert(File.Exists(dbPath), "Database file exists", $"Found at {dbPath}");

        var masterTables = new System.Collections.Generic.List<string>();
        using (var connection = new SqliteConnection($"Data Source={dbPath}"))
        {
            await connection.OpenAsync();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' ORDER BY name;";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                masterTables.Add(reader.GetString(0));
            }
        }

        Console.WriteLine($"Found tables in sqlite_master: {string.Join(", ", masterTables)}");
        Assert(masterTables.Contains("Khoas"), "Table 'Khoas' exists in sqlite_master");
        Assert(masterTables.Contains("Lops"), "Table 'Lops' exists in sqlite_master");
        Assert(masterTables.Contains("SinhViens"), "Table 'SinhViens' exists in sqlite_master");
        Assert(masterTables.Contains("Users"), "Table 'Users' exists in sqlite_master");

        // Inspect sqlite indexes
        var indexNames = new System.Collections.Generic.List<string>();
        using (var connection = new SqliteConnection($"Data Source={dbPath}"))
        {
            await connection.OpenAsync();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='index' AND name NOT LIKE 'sqlite_%';";
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                indexNames.Add(reader.GetString(0));
            }
        }
        Console.WriteLine($"Found indexes in sqlite_master: {string.Join(", ", indexNames)}");
        Assert(indexNames.Any(i => i.Contains("Khoa") || i.Contains("MaKhoa")), "Index on Khoa.MaKhoa exists");
        Assert(indexNames.Any(i => i.Contains("Lop") || i.Contains("MaLop")), "Index on Lop.MaLop exists");
        Assert(indexNames.Any(i => i.Contains("SinhVien") || i.Contains("MaSV")), "Index on SinhVien.MaSV exists");
        Assert(indexNames.Any(i => i.Contains("Email")), "Index on SinhVien.Email exists");
        Assert(indexNames.Any(i => i.Contains("User") || i.Contains("Username")), "Index on User.Username exists");

        // ============================================================================
        // 2. SEEDED DATA COUNTS & ENTITY INTEGRITY IN LIVE QuanLySinhVien.db
        // ============================================================================
        Console.WriteLine("\n--- SECTION 2: LIVE SEEDED RECORD COUNTS & DETAILS ---");

        var optionsLive = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        User? adminUser = null;
        using (var db = new QuanLySinhVienDbContext(optionsLive))
        {
            int khoaCount = await db.Khoas.CountAsync();
            int lopCount = await db.Lops.CountAsync();
            int sinhVienCount = await db.SinhViens.CountAsync();
            int userCount = await db.Users.CountAsync();

            Console.WriteLine($"Live Counts: Khoas={khoaCount}, Lops={lopCount}, SinhViens={sinhVienCount}, Users={userCount}");

            Assert(khoaCount == 4, "Seeded Khoas count matches exactly 4", $"Actual: {khoaCount}");
            Assert(lopCount == 5, "Seeded Lops count matches exactly 5", $"Actual: {lopCount}");
            Assert(sinhVienCount == 18, "Seeded SinhViens count matches exactly 18", $"Actual: {sinhVienCount}");
            Assert(userCount == 1, "Seeded Users count matches exactly 1", $"Actual: {userCount}");

            // Verify specific seeded faculties
            var maKhoas = await db.Khoas.Select(k => k.MaKhoa).ToListAsync();
            Console.WriteLine($"Seeded Khoa codes: {string.Join(", ", maKhoas)}");
            Assert(new System.Collections.Generic.HashSet<string>(maKhoas).SetEquals(new[] { "CNTT", "KTKD", "NNVH", "DTVT" }),
                "Seeded Khoas set contains CNTT, KTKD, NNVH, DTVT");

            // Verify specific seeded classes
            var maLops = await db.Lops.Select(l => l.MaLop).ToListAsync();
            Console.WriteLine($"Seeded Lop codes: {string.Join(", ", maLops)}");
            Assert(maLops.SequenceEqual(new[] { "CNTT-K20A", "CNTT-K20B", "KTKD-K19A", "KTKD-K20B", "NN-K21A" }),
                "Seeded Lops match CNTT-K20A, CNTT-K20B, KTKD-K19A, KTKD-K20B, NN-K21A");

            // Verify student academic tier spread
            var allStudents = await db.SinhViens.Include(s => s.Lop).ToListAsync();
            var xuatSacCount = allStudents.Count(s => s.HocLuc == "Xuất sắc");
            var gioiCount = allStudents.Count(s => s.HocLuc == "Giỏi");
            var khaCount = allStudents.Count(s => s.HocLuc == "Khá");
            var trungBinhCount = allStudents.Count(s => s.HocLuc == "Trung bình");
            var yeuCount = allStudents.Count(s => s.HocLuc == "Yếu");

            Console.WriteLine($"Academic Tiers: Xuất sắc={xuatSacCount}, Giỏi={gioiCount}, Khá={khaCount}, Trung bình={trungBinhCount}, Yếu={yeuCount}");
            Assert(xuatSacCount == 3, "Tier Xuất sắc count == 3", $"Actual: {xuatSacCount}");
            Assert(gioiCount == 4, "Tier Giỏi count == 4", $"Actual: {gioiCount}");
            Assert(khaCount == 5, "Tier Khá count == 5", $"Actual: {khaCount}");
            Assert(trungBinhCount == 4, "Tier Trung bình count == 4", $"Actual: {trungBinhCount}");
            Assert(yeuCount == 2, "Tier Yếu count == 2", $"Actual: {yeuCount}");

            adminUser = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin");
        }

        // ============================================================================
        // 3. ADMIN USER & PASSWORD HASHER VERIFICATION
        // ============================================================================
        Console.WriteLine("\n--- SECTION 3: ADMIN PASSWORD HASHER EMPIRICAL VERIFICATION ---");

        Assert(adminUser != null, "Admin user 'admin' exists in database");
        if (adminUser != null)
        {
            Assert(adminUser.Username == "admin", "Admin username == 'admin'");
            Assert(adminUser.Role == "Admin", "Admin role == 'Admin'");
            Assert(adminUser.Email == "admin@qlsv.edu.vn", "Admin email == 'admin@qlsv.edu.vn'");
            Assert(!string.IsNullOrWhiteSpace(adminUser.PasswordHash), "Admin password hash is not empty", adminUser.PasswordHash);

            var passwordHasher = new PasswordHasher<User>();

            // Valid password check
            var successResult = passwordHasher.VerifyHashedPassword(adminUser, adminUser.PasswordHash, "Admin@123");
            Assert(successResult == PasswordVerificationResult.Success || successResult == PasswordVerificationResult.SuccessRehashNeeded,
                "PasswordHasher verifies 'Admin@123' successfully", $"Result: {successResult}");

            // Negative check: wrong password
            var failedResult = passwordHasher.VerifyHashedPassword(adminUser, adminUser.PasswordHash, "WrongPassword");
            Assert(failedResult == PasswordVerificationResult.Failed,
                "PasswordHasher correctly rejects 'WrongPassword'", $"Result: {failedResult}");

            // Negative check: empty password
            var emptyResult = passwordHasher.VerifyHashedPassword(adminUser, adminUser.PasswordHash, "");
            Assert(emptyResult == PasswordVerificationResult.Failed,
                "PasswordHasher correctly rejects empty password", $"Result: {emptyResult}");

            // Negative check: casing sensitivity
            var caseResult = passwordHasher.VerifyHashedPassword(adminUser, adminUser.PasswordHash, "admin@123");
            Assert(caseResult == PasswordVerificationResult.Failed,
                "PasswordHasher correctly rejects lowercase 'admin@123'", $"Result: {caseResult}");
        }

        // ============================================================================
        // 4. ADVERSARIAL RELATIONAL INTEGRITY & SCHEMA CONSTRAINT STRESS TESTS
        // Tested on an isolated scratch clone to leave QuanLySinhVien.db pristine
        // ============================================================================
        Console.WriteLine("\n--- SECTION 4: ADVERSARIAL STRESS-TESTING (ON CLONED DB) ---");

        string scratchDb = Path.Combine(Path.GetDirectoryName(dbPath)!, "challenger_scratch_test.db");
        if (File.Exists(scratchDb)) File.Delete(scratchDb);
        File.Copy(dbPath, scratchDb, true);

        try
        {
            var optionsScratch = new DbContextOptionsBuilder<QuanLySinhVienDbContext>()
                .UseSqlite($"Data Source={scratchDb}")
                .Options;

            // Test 4.1: Unique MaKhoa
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    db.Khoas.Add(new Khoa { MaKhoa = "CNTT", TenKhoa = "Duplicate Khoa" });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Unique MaKhoa violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects duplicate MaKhoa ('CNTT')");
            }

            // Test 4.2: Unique MaLop
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var k = await db.Khoas.FirstAsync();
                    db.Lops.Add(new Lop { MaLop = "CNTT-K20A", TenLop = "Duplicate Lop", KhoaId = k.Id });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Unique MaLop violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects duplicate MaLop ('CNTT-K20A')");
            }

            // Test 4.3: Unique MaSV
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var l = await db.Lops.FirstAsync();
                    db.SinhViens.Add(new SinhVien
                    {
                        MaSV = "SV001",
                        HoTen = "Duplicate Student",
                        Email = "unique.email@test.com",
                        DiemTrungBinh = 8.0,
                        LopId = l.Id
                    });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Unique MaSV violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects duplicate MaSV ('SV001')");
            }

            // Test 4.4: Unique Student Email
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var l = await db.Lops.FirstAsync();
                    db.SinhViens.Add(new SinhVien
                    {
                        MaSV = "SV999",
                        HoTen = "Duplicate Email Student",
                        Email = "an.nv@student.edu.vn", // Existing SV001 email
                        DiemTrungBinh = 8.0,
                        LopId = l.Id
                    });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Unique Email violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects duplicate SinhVien Email ('an.nv@student.edu.vn')");
            }

            // Test 4.5: Unique User Username
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    db.Users.Add(new User
                    {
                        Username = "admin",
                        PasswordHash = "hash",
                        FullName = "Duplicate Admin",
                        Email = "admin2@qlsv.edu.vn",
                        Role = "Admin"
                    });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Unique Username violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects duplicate User.Username ('admin')");
            }

            // Test 4.6: Foreign Key Enforcement: Insert Lop with Non-Existent KhoaId
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    db.Lops.Add(new Lop { MaLop = "TEST-NONEXIST-KHOA", TenLop = "Test Lop", KhoaId = 999999 });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Foreign Key KhoaId violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects inserting Lop with non-existent KhoaId (999999)");
            }

            // Test 4.7: Foreign Key Enforcement: Insert SinhVien with Non-Existent LopId
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    db.SinhViens.Add(new SinhVien
                    {
                        MaSV = "SV_NONEXIST_LOP",
                        HoTen = "Test Student",
                        Email = "sv_nonexist@test.com",
                        DiemTrungBinh = 7.0,
                        LopId = 999999
                    });
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Foreign Key LopId violation: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects inserting SinhVien with non-existent LopId (999999)");
            }

            // Test 4.8: Restrict Delete: Delete Khoa with Child Lops
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var khoaWithLops = await db.Khoas.Include(k => k.Lops).FirstAsync(k => k.Lops.Any());
                    db.Khoas.Remove(khoaWithLops);
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Restrict delete on Khoa: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB restricts deletion of Khoa with existing Lops");
            }

            // Test 4.9: Restrict Delete: Delete Lop with Child SinhViens
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var lopWithStudents = await db.Lops.Include(l => l.SinhViens).FirstAsync(l => l.SinhViens.Any());
                    db.Lops.Remove(lopWithStudents);
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] Restrict delete on Lop: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB restricts deletion of Lop with existing SinhViens");
            }

            // Test 4.10: NOT NULL Constraint on Required Fields
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                bool threw = false;
                try
                {
                    var k = new Khoa { MaKhoa = null!, TenKhoa = "Null MaKhoa" };
                    db.Khoas.Add(k);
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateException ex)
                {
                    threw = true;
                    Console.WriteLine($"[Captured expected exception] NOT NULL MaKhoa: {ex.InnerException?.Message ?? ex.Message}");
                }
                Assert(threw, "DB rejects Khoa with NULL MaKhoa");
            }

            // Test 4.11: DbInitializer Idempotency
            using (var db = new QuanLySinhVienDbContext(optionsScratch))
            {
                await DbInitializer.InitializeAsync(db);
                int kCount = await db.Khoas.CountAsync();
                int lCount = await db.Lops.CountAsync();
                int sCount = await db.SinhViens.CountAsync();
                int uCount = await db.Users.CountAsync();

                Assert(kCount == 4 && lCount == 5 && sCount == 18 && uCount == 1,
                    "DbInitializer is idempotent (running twice maintains 4, 5, 18, 1 without error)",
                    $"Counts: Khoa={kCount}, Lop={lCount}, SinhVien={sCount}, User={uCount}");
            }
        }
        finally
        {
            if (File.Exists(scratchDb))
            {
                try { File.Delete(scratchDb); } catch { }
            }
        }

        Console.WriteLine("\n================================================================================");
        Console.WriteLine($"VERIFICATION SUMMARY: {passedTests} PASSED, {failedTests} FAILED");
        Console.WriteLine("================================================================================");

        return failedTests == 0 ? 0 : 1;
    }
}
