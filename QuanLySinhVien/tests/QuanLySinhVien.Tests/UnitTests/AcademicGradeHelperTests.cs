using QuanLySinhVien.Helpers;
using QuanLySinhVien.Models;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace QuanLySinhVien.Tests.UnitTests;

public class AcademicGradeHelperTests
{
    #region 1. Exact Boundary Tests (GetHocLuc)

    [Theory]
    // 5 Tiers Exact Boundaries
    [InlineData(10.0, "Xuất sắc")]
    [InlineData(9.0, "Xuất sắc")]
    [InlineData(8.99, "Giỏi")]
    [InlineData(8.0, "Giỏi")]
    [InlineData(7.99, "Khá")]
    [InlineData(6.5, "Khá")]
    [InlineData(6.49, "Trung bình")]
    [InlineData(5.0, "Trung bình")]
    [InlineData(4.99, "Yếu")]
    [InlineData(0.0, "Yếu")]
    // Sub-boundaries
    [InlineData(9.5, "Xuất sắc")]
    [InlineData(8.5, "Giỏi")]
    [InlineData(7.5, "Khá")]
    [InlineData(6.0, "Trung bình")]
    [InlineData(2.5, "Yếu")]
    public void GetHocLuc_ReturnsCorrectTier_ForBoundariesAndEquivalences(double dtb, string expectedTier)
    {
        var actual = AcademicGradeHelper.GetHocLuc(dtb);
        Assert.Equal(expectedTier, actual);
    }

    #endregion

    #region 2. 4.0 Scale Conversion Tests (GetDiemHe4)

    [Theory]
    [InlineData(10.0, 4.0)]
    [InlineData(9.0, 4.0)]
    [InlineData(8.99, 4.0)]
    [InlineData(8.5, 4.0)]
    [InlineData(8.49, 3.5)]
    [InlineData(8.0, 3.5)]
    [InlineData(7.99, 3.0)]
    [InlineData(7.0, 3.0)]
    [InlineData(6.99, 2.5)]
    [InlineData(6.5, 2.5)]
    [InlineData(6.49, 2.0)]
    [InlineData(5.5, 2.0)]
    [InlineData(5.49, 1.5)]
    [InlineData(5.0, 1.5)]
    [InlineData(4.99, 1.0)]
    [InlineData(4.0, 1.0)]
    [InlineData(3.99, 0.0)]
    [InlineData(0.0, 0.0)]
    public void GetDiemHe4_ReturnsCorrectScale_ForBoundaries(double dtb, double expectedHe4)
    {
        var actual = AcademicGradeHelper.GetDiemHe4(dtb);
        Assert.Equal(expectedHe4, actual, precision: 2);
    }

    #endregion

    #region 3. Letter Grade Tests (GetDiemChu)

    [Theory]
    [InlineData(10.0, "A+")]
    [InlineData(9.0, "A+")]
    [InlineData(8.99, "A")]
    [InlineData(8.5, "A")]
    [InlineData(8.49, "B+")]
    [InlineData(8.0, "B+")]
    [InlineData(7.99, "B")]
    [InlineData(7.0, "B")]
    [InlineData(6.99, "C+")]
    [InlineData(6.5, "C+")]
    [InlineData(6.49, "C")]
    [InlineData(5.5, "C")]
    [InlineData(5.49, "D+")]
    [InlineData(5.0, "D+")]
    [InlineData(4.99, "D")]
    [InlineData(4.0, "D")]
    [InlineData(3.99, "F")]
    [InlineData(0.0, "F")]
    public void GetDiemChu_ReturnsCorrectLetter_ForBoundaries(double dtb, string expectedLetter)
    {
        var actual = AcademicGradeHelper.GetDiemChu(dtb);
        Assert.Equal(expectedLetter, actual);
    }

    #endregion

    #region 4. Bootstrap Badge Class Tests (GetBadgeClass)

    [Theory]
    [InlineData(10.0, "badge bg-success")]
    [InlineData(9.0, "badge bg-success")]
    [InlineData(8.99, "badge bg-primary")]
    [InlineData(8.0, "badge bg-primary")]
    [InlineData(7.99, "badge bg-info text-dark")]
    [InlineData(6.5, "badge bg-info text-dark")]
    [InlineData(6.49, "badge bg-warning text-dark")]
    [InlineData(5.0, "badge bg-warning text-dark")]
    [InlineData(4.99, "badge bg-danger")]
    [InlineData(0.0, "badge bg-danger")]
    public void GetBadgeClass_ReturnsCorrectCssBadge_ForBoundaries(double dtb, string expectedClass)
    {
        var actual = AcademicGradeHelper.GetBadgeClass(dtb);
        Assert.Equal(expectedClass, actual);
    }

    #endregion

    #region 5. Stress Testing & Adversarial Edge Cases

    [Theory]
    [InlineData(-0.01, "Yếu", 0.0, "F", "badge bg-danger")]
    [InlineData(-5.0, "Yếu", 0.0, "F", "badge bg-danger")]
    [InlineData(-100.0, "Yếu", 0.0, "F", "badge bg-danger")]
    [InlineData(10.01, "Xuất sắc", 4.0, "A+", "badge bg-success")]
    [InlineData(100.0, "Xuất sắc", 4.0, "A+", "badge bg-success")]
    [InlineData(double.PositiveInfinity, "Xuất sắc", 4.0, "A+", "badge bg-success")]
    [InlineData(double.NegativeInfinity, "Yếu", 0.0, "F", "badge bg-danger")]
    [InlineData(double.NaN, "Yếu", 0.0, "F", "badge bg-danger")]
    public void AcademicGradeHelper_HandlesAdversarialInputs_WithoutCrashing(
        double dtb, string expectedHocLuc, double expectedHe4, string expectedDiemChu, string expectedBadge)
    {
        Assert.Equal(expectedHocLuc, AcademicGradeHelper.GetHocLuc(dtb));
        Assert.Equal(expectedHe4, AcademicGradeHelper.GetDiemHe4(dtb));
        Assert.Equal(expectedDiemChu, AcademicGradeHelper.GetDiemChu(dtb));
        Assert.Equal(expectedBadge, AcademicGradeHelper.GetBadgeClass(dtb));
    }

    [Theory]
    [InlineData(8.9999, "Giỏi")]
    [InlineData(7.9999, "Khá")]
    [InlineData(6.4999, "Trung bình")]
    [InlineData(4.9999, "Yếu")]
    public void AcademicGradeHelper_NearBoundariesPrecision_MaintainsLowerTier(double dtb, string expectedHocLuc)
    {
        Assert.Equal(expectedHocLuc, AcademicGradeHelper.GetHocLuc(dtb));
    }

    #endregion

    #region 6. SinhVien Model Integration & DataAnnotation Validation

    [Fact]
    public void SinhVien_ComputedProperties_ReflectAcademicGradeHelper()
    {
        var sv = new SinhVien
        {
            MaSV = "SV999",
            HoTen = "Boundary Test Student",
            Email = "test@student.edu.vn",
            DiemTrungBinh = 9.0,
            LopId = 1
        };

        Assert.Equal("Xuất sắc", sv.HocLuc);
        Assert.Equal(4.0, sv.DiemHe4);
        Assert.Equal("A+", sv.DiemChu);
        Assert.Equal("badge bg-success", sv.HocLucBadgeClass);

        sv.DiemTrungBinh = 8.99;
        Assert.Equal("Giỏi", sv.HocLuc);
        Assert.Equal(4.0, sv.DiemHe4);
        Assert.Equal("A", sv.DiemChu);
        Assert.Equal("badge bg-primary", sv.HocLucBadgeClass);

        sv.DiemTrungBinh = 4.99;
        Assert.Equal("Yếu", sv.HocLuc);
        Assert.Equal(1.0, sv.DiemHe4);
        Assert.Equal("D", sv.DiemChu);
        Assert.Equal("badge bg-danger", sv.HocLucBadgeClass);
    }

    [Theory]
    [InlineData(0.0, true)]
    [InlineData(5.5, true)]
    [InlineData(10.0, true)]
    [InlineData(-0.1, false)]
    [InlineData(10.1, false)]
    [InlineData(-10.0, false)]
    [InlineData(100.0, false)]
    public void SinhVien_DiemTrungBinh_RangeValidation(double dtb, bool expectedValid)
    {
        var sv = new SinhVien
        {
            MaSV = "SV100",
            HoTen = "Validation Student",
            Email = "valid@student.edu.vn",
            GioiTinh = "Nam",
            NgaySinh = new DateTime(2004, 1, 1),
            LopId = 1,
            DiemTrungBinh = dtb
        };

        var context = new ValidationContext(sv) { MemberName = nameof(SinhVien.DiemTrungBinh) };
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateProperty(sv.DiemTrungBinh, context, results);

        Assert.Equal(expectedValid, isValid);
    }

    #endregion
}
