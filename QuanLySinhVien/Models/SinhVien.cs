using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using QuanLySinhVien.Helpers;

namespace QuanLySinhVien.Models;

public class SinhVien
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
    public DateTime NgaySinh { get; set; }

    [Required(ErrorMessage = "Giới tính không được để trống")]
    [StringLength(10)]
    [RegularExpression("^(Nam|Nữ|Khác)$", ErrorMessage = "Giới tính chỉ được chọn Nam, Nữ hoặc Khác")]
    [Display(Name = "Giới tính")]
    public string GioiTinh { get; set; } = "Nam"; // "Nam", "Nữ", "Khác"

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

    [Display(Name = "Ngày tạo")]
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    [Display(Name = "Ngày cập nhật")]
    public DateTime? NgayCapNhat { get; set; }

    [StringLength(255)]
    [Display(Name = "Ảnh đại diện")]
    public string? HinhAnh { get; set; }

    // Navigation Properties
    public virtual Lop? Lop { get; set; }

    // Computed Academic Logic
    [NotMapped]
    [Display(Name = "Học lực")]
    public string HocLuc => AcademicGradeHelper.GetHocLuc(DiemTrungBinh);

    [NotMapped]
    [Display(Name = "Điểm Hệ 4")]
    public double DiemHe4 => AcademicGradeHelper.GetDiemHe4(DiemTrungBinh);

    [NotMapped]
    [Display(Name = "Điểm chữ")]
    public string DiemChu => AcademicGradeHelper.GetDiemChu(DiemTrungBinh);

    [NotMapped]
    [Display(Name = "Badge Xếp loại")]
    public string HocLucBadgeClass => AcademicGradeHelper.GetBadgeClass(DiemTrungBinh);
}
