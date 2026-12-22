namespace QuanLySinhVien.ViewModels;

public class CsvImportResultViewModel
{
    public int ImportedCount { get; set; }
    public int FailedCount { get; set; }
    public List<string> Errors { get; set; } = new();
    public bool HasResults => ImportedCount > 0 || FailedCount > 0 || Errors.Count > 0;
}
