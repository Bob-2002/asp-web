using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.ViewModels;

public class LopFormViewModel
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

    [BindNever]
    [ValidateNever]
    public SelectList? KhoaList { get; set; }

    public static LopFormViewModel FromEntity(Lop entity, SelectList? khoaList = null) => new()
    {
        Id = entity.Id,
        MaLop = entity.MaLop,
        TenLop = entity.TenLop,
        KhoaId = entity.KhoaId,
        NienKhoa = entity.NienKhoa,
        CoVanHocTap = entity.CoVanHocTap,
        KhoaList = khoaList
    };
}
