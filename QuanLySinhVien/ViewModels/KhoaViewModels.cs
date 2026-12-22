using System.ComponentModel.DataAnnotations;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.ViewModels;

public class KhoaFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Mã khoa không được để trống")]
    [StringLength(20, MinimumLength = 2, ErrorMessage = "Mã khoa từ 2 đến 20 ký tự")]
    [Display(Name = "Mã Khoa")]
    public string MaKhoa { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên khoa không được để trống")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên khoa từ 3 đến 100 ký tự")]
    [Display(Name = "Tên Khoa")]
    public string TenKhoa { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự")]
    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày thành lập")]
    public DateTime? NgayThanhLap { get; set; }

    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [StringLength(100)]
    [Display(Name = "Email liên hệ")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [StringLength(15)]
    [Display(Name = "Số điện thoại")]
    public string? SoDienThoai { get; set; }

    public static KhoaFormViewModel FromEntity(Khoa entity) => new()
    {
        Id = entity.Id,
        MaKhoa = entity.MaKhoa,
        TenKhoa = entity.TenKhoa,
        MoTa = entity.MoTa,
        NgayThanhLap = entity.NgayThanhLap,
        Email = entity.Email,
        SoDienThoai = entity.SoDienThoai
    };
}

public class KhoaListItemViewModel
{
    public int Id { get; set; }
    public string MaKhoa { get; set; } = string.Empty;
    public string TenKhoa { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public DateTime? NgayThanhLap { get; set; }
    public string? Email { get; set; }
    public string? SoDienThoai { get; set; }
    public int SoLuongLop { get; set; }
    public int SoLuongSinhVien { get; set; }
}
