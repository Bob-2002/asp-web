namespace QuanLySinhVien.ViewModels;

public class LopListItemViewModel
{
    public int Id { get; set; }
    public string MaLop { get; set; } = string.Empty;
    public string TenLop { get; set; } = string.Empty;
    public int KhoaId { get; set; }
    public string? TenKhoa { get; set; }
    public string? NienKhoa { get; set; }
    public string? CoVanHocTap { get; set; }
    public int SoLuongSinhVien { get; set; }
    public double? DiemTrungBinhLop { get; set; }
}
