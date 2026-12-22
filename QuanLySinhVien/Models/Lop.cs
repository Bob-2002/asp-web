using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLySinhVien.Models;

public class Lop
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Mã lớp không được để trống")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Mã lớp từ 2 đến 20 ký tự")]
    [Display(Name = "Mã Lớp")]
    public string MaLop { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên lớp không được để trống")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên lớp từ 3 đến 100 ký tự")]
    [Display(Name = "Tên Lớp")]
    public string TenLop { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn Khoa trực thuộc")]
    [Display(Name = "Khoa trực thuộc")]
    public int KhoaId { get; set; }

    [StringLength(20)]
    [Display(Name = "Niên khóa")]
    public string? NienKhoa { get; set; }

    [StringLength(100)]
    [Display(Name = "Cố vấn học tập")]
    public string? CoVanHocTap { get; set; }

    // Navigation Properties
    public virtual Khoa? Khoa { get; set; }
    public virtual ICollection<SinhVien> SinhViens { get; set; } = new List<SinhVien>();

    // Helper properties
    [NotMapped]
    public int SoLuongSinhVien => SinhViens?.Count ?? 0;

    [NotMapped]
    public double? DiemTrungBinhLop => SinhViens != null && SinhViens.Any()
        ? Math.Round(SinhViens.Average(s => s.DiemTrungBinh), 2)
        : null;
}
