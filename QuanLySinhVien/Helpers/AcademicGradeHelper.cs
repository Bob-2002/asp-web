namespace QuanLySinhVien.Helpers;

public static class AcademicGradeHelper
{
    public static string GetHocLuc(double dtb) => dtb switch
    {
        >= 9.0 => "Xuất sắc",
        >= 8.0 => "Giỏi",
        >= 6.5 => "Khá",
        >= 5.0 => "Trung bình",
        _ => "Yếu"
    };

    public static double GetDiemHe4(double dtb) => dtb switch
    {
        >= 8.5 => 4.0,
        >= 8.0 => 3.5,
        >= 7.0 => 3.0,
        >= 6.5 => 2.5,
        >= 5.5 => 2.0,
        >= 5.0 => 1.5,
        >= 4.0 => 1.0,
        _ => 0.0
    };

    public static string GetDiemChu(double dtb) => dtb switch
    {
        >= 9.0 => "A+",
        >= 8.5 => "A",
        >= 8.0 => "B+",
        >= 7.0 => "B",
        >= 6.5 => "C+",
        >= 5.5 => "C",
        >= 5.0 => "D+",
        >= 4.0 => "D",
        _ => "F"
    };

    public static string GetBadgeClass(double dtb) => dtb switch
    {
        >= 9.0 => "badge bg-success",
        >= 8.0 => "badge bg-primary",
        >= 6.5 => "badge bg-info text-dark",
        >= 5.0 => "badge bg-warning text-dark",
        _ => "badge bg-danger"
    };
}
