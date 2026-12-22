using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;

namespace QuanLySinhVien.ViewModels;

public class SinhVienIndexViewModel
{
    public PaginatedList<SinhVien> Students { get; set; } = null!;
    public string? SearchTerm { get; set; }
    public int? KhoaId { get; set; }
    public int? LopId { get; set; }
    public string? HocLuc { get; set; }
    public string? SortBy { get; set; }
    public SelectList KhoaList { get; set; } = null!;
    public SelectList LopList { get; set; } = null!;
    public SelectList? HocLucList { get; set; }
    public SelectList? SortByList { get; set; }
    public int TotalCount { get; set; }
}
