using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.Data;

public class QuanLySinhVienDbContext : DbContext
{
    public QuanLySinhVienDbContext(DbContextOptions<QuanLySinhVienDbContext> options)
        : base(options)
    {
    }

    public DbSet<Khoa> Khoas => Set<Khoa>();
    public DbSet<Lop> Lops => Set<Lop>();
    public DbSet<SinhVien> SinhViens => Set<SinhVien>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Khoa Configuration
        modelBuilder.Entity<Khoa>(entity =>
        {
            entity.ToTable("Khoas");
            entity.HasKey(k => k.Id);
            entity.HasIndex(k => k.MaKhoa).IsUnique();
            entity.Property(k => k.MaKhoa).IsRequired().HasMaxLength(20);
            entity.Property(k => k.TenKhoa).IsRequired().HasMaxLength(100);
            entity.Property(k => k.MoTa).HasMaxLength(500);
            entity.Property(k => k.Email).HasMaxLength(100);
            entity.Property(k => k.SoDienThoai).HasMaxLength(15);
        });

        // Lop Configuration
        modelBuilder.Entity<Lop>(entity =>
        {
            entity.ToTable("Lops");
            entity.HasKey(l => l.Id);
            entity.HasIndex(l => l.MaLop).IsUnique();
            entity.Property(l => l.MaLop).IsRequired().HasMaxLength(20);
            entity.Property(l => l.TenLop).IsRequired().HasMaxLength(100);
            entity.Property(l => l.NienKhoa).HasMaxLength(20);
            entity.Property(l => l.CoVanHocTap).HasMaxLength(100);

            // 1 Khoa -> N Lop (Restrict cascade to prevent accidental mass deletion)
            entity.HasOne(l => l.Khoa)
                  .WithMany(k => k.Lops)
                  .HasForeignKey(l => l.KhoaId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // SinhVien Configuration
        modelBuilder.Entity<SinhVien>(entity =>
        {
            entity.ToTable("SinhViens");
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.MaSV).IsUnique();
            entity.HasIndex(s => s.Email).IsUnique();
            entity.Property(s => s.MaSV).IsRequired().HasMaxLength(20);
            entity.Property(s => s.HoTen).IsRequired().HasMaxLength(100);
            entity.Property(s => s.GioiTinh).IsRequired().HasMaxLength(10);
            entity.Property(s => s.Email).IsRequired().HasMaxLength(100);
            entity.Property(s => s.SoDienThoai).HasMaxLength(15);
            entity.Property(s => s.DiaChi).HasMaxLength(200);
            entity.Property(s => s.DiemTrungBinh).IsRequired();
            entity.Property(s => s.HinhAnh).HasMaxLength(255);

            // 1 Lop -> N SinhVien (Restrict cascade deletion)
            entity.HasOne(s => s.Lop)
                  .WithMany(l => l.SinhViens)
                  .HasForeignKey(s => s.LopId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // User Configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.Username).IsUnique();
            entity.Property(u => u.Username).IsRequired().HasMaxLength(50);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(255);
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(100);
            entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
        });
    }
}
