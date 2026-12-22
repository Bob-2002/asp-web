using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.ViewModels;

public class SinhVienFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Mã sinh viên không được để trống")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "Mã sinh viên từ 3 đến 20 ký tự")]
    [Display(Name = "Mã Sinh viên")]
    public string MaSV { get; set; } = string.Empty;

    [Required(ErrorMessage = "Họ và tên không được để trống")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ và tên từ 2 đến 100 ký tự")]
    [Display(Name = "Họ và tên")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ngày sinh không được để trống")]
    [DataType(DataType.Date)]
    [BirthDateRange(15, 100, ErrorMessage = "Ngày sinh không hợp lệ (tuổi sinh viên phải từ 15 đến 100 tuổi)")]
    [Display(Name = "Ngày sinh")]
    public DateTime NgaySinh { get; set; } = DateTime.Today.AddYears(-18);

    [Required(ErrorMessage = "Giới tính không được để trống")]
    [StringLength(10)]
    [RegularExpression("^(Nam|Nữ|Khác)$", ErrorMessage = "Giới tính chỉ được chọn Nam, Nữ hoặc Khác")]
    [Display(Name = "Giới tính")]
    public string GioiTinh { get; set; } = "Nam";

    [Required(ErrorMessage = "Email không được để trống")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng")]
    [StringLength(100)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [RegularExpression(@"^(0[3|5|7|8|9])[0-9]{8}$", ErrorMessage = "Số điện thoại di động Việt Nam không đúng định dạng (10 chữ số)")]
    [StringLength(15)]
    [Display(Name = "Số điện thoại")]
    public string? SoDienThoai { get; set; }

    [StringLength(200)]
    [Display(Name = "Địa chỉ")]
    public string? DiaChi { get; set; }

    [Required(ErrorMessage = "Điểm trung bình không được để trống")]
    [Range(0.0, 10.0, ErrorMessage = "Điểm trung bình phải từ 0.0 đến 10.0")]
    [Display(Name = "Điểm trung bình (Hệ 10)")]
    [DisplayFormat(DataFormatString = "{0:N2}", ApplyFormatInEditMode = true)]
    public double DiemTrungBinh { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn Lớp học")]
    [Display(Name = "Lớp học")]
    public int LopId { get; set; }

    [StringLength(255)]
    [Display(Name = "Ảnh đại diện")]
    public string? HinhAnh { get; set; }

    [BindNever]
    [ValidateNever]
    public SelectList? LopList { get; set; }

    public static SinhVienFormViewModel FromEntity(SinhVien entity, SelectList? lopList = null) => new()
    {
        Id = entity.Id,
        MaSV = entity.MaSV,
        HoTen = entity.HoTen,
        NgaySinh = entity.NgaySinh,
        GioiTinh = entity.GioiTinh,
        Email = entity.Email,
        SoDienThoai = entity.SoDienThoai,
        DiaChi = entity.DiaChi,
        DiemTrungBinh = entity.DiemTrungBinh,
        LopId = entity.LopId,
        HinhAnh = entity.HinhAnh,
        LopList = lopList
    };
}
