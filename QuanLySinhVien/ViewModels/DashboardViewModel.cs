using QuanLySinhVien.Models;

namespace QuanLySinhVien.ViewModels;

public class DashboardViewModel
{
    // Summary statistics
    public int TotalStudents { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalClasses { get; set; }
    public double AverageGpa { get; set; }

    // Academic & demographic insights
    public int ScholarshipCount { get; set; } // GPA >= 8.5
    public int WarningCount { get; set; }     // GPA < 5.0
    public int MaleCount { get; set; }
    public int FemaleCount { get; set; }

    // Grade distribution breakdown
    public List<GradeDistributionItem> GradeDistribution { get; set; } = new();

    // Faculty breakdown
    public List<FacultyStatItem> FacultyStats { get; set; } = new();

    // Top 5 students
    public List<SinhVien> TopStudents { get; set; } = new();
}

public class GradeDistributionItem
{
    public string Classification { get; set; } = string.Empty; // "Xuất sắc", "Giỏi", "Khá", "Trung bình", "Yếu"
    public string GpaRange { get; set; } = string.Empty;       // "9.0 - 10.0", "8.0 - 8.9", "6.5 - 7.9", "5.0 - 6.4", "< 5.0"
    public int Count { get; set; }
    public double Percentage { get; set; }
    public string ColorHex { get; set; } = string.Empty;        // "#198754", "#0d6efd", "#0dcaf0", "#ffc107", "#dc3545"
    public string BadgeClass { get; set; } = string.Empty;      // "bg-success", "bg-primary", "bg-info text-dark", "bg-warning text-dark", "bg-danger"
}

public class FacultyStatItem
{
    public string TenKhoa { get; set; } = string.Empty;
    public string MaKhoa { get; set; } = string.Empty;
    public int ClassCount { get; set; }
    public int StudentCount { get; set; }
}
