using System.ComponentModel.DataAnnotations;

namespace QuanLySinhVien.Helpers;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public sealed class BirthDateRangeAttribute : ValidationAttribute
{
    public int MinAge { get; }
    public int MaxAge { get; }

    public BirthDateRangeAttribute(int minAge = 15, int maxAge = 100)
    {
        MinAge = minAge;
        MaxAge = maxAge;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateTime birthDate)
        {
            return ValidationResult.Success;
        }

        var memberNames = string.IsNullOrEmpty(validationContext.MemberName)
            ? null
            : new[] { validationContext.MemberName };

        var today = DateTime.Today;
        if (birthDate.Date > today)
        {
            return new ValidationResult("Ngày sinh không được ở tương lai.", memberNames);
        }

        var minDate = today.AddYears(-MaxAge);
        var maxDate = today.AddYears(-MinAge);
        if (birthDate.Date > maxDate || birthDate.Date < minDate)
        {
            return new ValidationResult(
                ErrorMessage ?? $"Tuổi sinh viên phải từ {MinAge} đến {MaxAge} tuổi.",
                memberNames);
        }

        return ValidationResult.Success;
    }
}
