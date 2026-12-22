using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Controllers;

[Authorize]
public class SinhVienController : Controller
{
    private readonly ISinhVienService _sinhVienService;
    private readonly ICsvExportService _csvExportService;
    private readonly ICsvImportService _csvImportService;
    private readonly IAvatarStorageService _avatarStorageService;
    private readonly ILogger<SinhVienController> _logger;

    public SinhVienController(
        ISinhVienService sinhVienService,
        ICsvExportService csvExportService,
        ICsvImportService csvImportService,
        IAvatarStorageService avatarStorageService,
        ILogger<SinhVienController> logger)
    {
        _sinhVienService = sinhVienService;
        _csvExportService = csvExportService;
        _csvImportService = csvImportService;
        _avatarStorageService = avatarStorageService;
        _logger = logger;
    }

    // GET: SinhVien
    public async Task<IActionResult> Index(
        string? searchTerm,
        int? khoaId,
        int? lopId,
        int pageNumber = 1,
        string? hocLuc = null,
        string? sortBy = null)
    {
        var viewModel = await _sinhVienService.GetIndexViewModelAsync(
            searchTerm, khoaId, lopId, pageNumber, hocLuc, sortBy);
        return View(viewModel);
    }

    // GET: SinhVien/ExportCsv
    [HttpGet]
    public async Task<IActionResult> ExportCsv(
        string? searchTerm = null,
        int? khoaId = null,
        int? lopId = null,
        string? hocLuc = null,
        string? sortBy = null)
    {
        var students = await _sinhVienService.GetFilteredStudentsAsync(searchTerm, khoaId, lopId, hocLuc, sortBy);
        var csvBytes = _csvExportService.ExportStudentsToCsv(students);
        var fileName = $"DanhSachSinhVien_{DateTime.Now:yyyyMMdd_HHmm}.csv";
        return File(csvBytes, "text/csv; charset=utf-8", fileName);
    }

    // GET: SinhVien/ImportCsv
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult ImportCsv()
    {
        return View(new CsvImportResultViewModel());
    }

    // POST: SinhVien/ImportCsv
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportCsv(IFormFile? csvFile)
    {
        if (csvFile == null || csvFile.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn tệp CSV để nhập dữ liệu.");
            return View(new CsvImportResultViewModel());
        }

        var result = await _csvImportService.ImportStudentsAsync(csvFile);
        if (result.ImportedCount > 0 && result.FailedCount == 0 && result.Errors.Count == 0)
        {
            TempData["SuccessMessage"] = $"Đã nhập thành công {result.ImportedCount} sinh viên từ tệp CSV.";
            return RedirectToAction(nameof(Index));
        }

        if (result.ImportedCount > 0)
        {
            TempData["SuccessMessage"] = $"Đã nhập {result.ImportedCount} sinh viên hợp lệ; có {result.FailedCount} dòng lỗi cần kiểm tra.";
        }

        return View(result);
    }

    // GET: SinhVien/DownloadImportTemplate
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult DownloadImportTemplate()
    {
        var bytes = _csvImportService.GetImportTemplateCsv();
        return File(bytes, "text/csv; charset=utf-8", "MauNhapSinhVien.csv");
    }

    // GET: SinhVien/GetLopsByKhoa?khoaId=1
    [HttpGet]
    public async Task<IActionResult> GetLopsByKhoa(int? khoaId)
    {
        var lops = await _sinhVienService.GetLopsByKhoaAsync(khoaId);
        return Json(lops);
    }

    // GET: SinhVien/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVien = await _sinhVienService.GetDetailsAsync(id.Value);
        if (sinhVien == null)
        {
            return NotFound();
        }

        return View(sinhVien);
    }

    // GET: SinhVien/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new SinhVienFormViewModel
        {
            NgaySinh = DateTime.Today.AddYears(-18),
            GioiTinh = "Nam",
            LopList = await _sinhVienService.GetLopSelectListAsync()
        };
        return View(model);
    }

    // POST: SinhVien/Create
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SinhVienFormViewModel model, IFormFile? avatarFile = null)
    {
        await ValidateBusinessRulesAsync(model, excludeId: null, avatarFile);

        if (ModelState.IsValid)
        {
            string? savedAvatarPath = null;
            try
            {
                var resolvedAvatar = avatarFile != null && avatarFile.Length > 0
                    ? (savedAvatarPath = await _avatarStorageService.SaveAvatarFileAsync(avatarFile))
                    : (string.IsNullOrWhiteSpace(model.HinhAnh) ? null : model.HinhAnh.Trim());

                await _sinhVienService.CreateAsync(model, resolvedAvatar);
                TempData["SuccessMessage"] = "Thêm mới Sinh viên thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                if (savedAvatarPath != null)
                {
                    _avatarStorageService.DeleteAvatarFileIfLocal(savedAvatarPath);
                }
                throw;
            }
        }

        model.LopList = await _sinhVienService.GetLopSelectListAsync(model.LopId);
        return View(model);
    }

    // GET: SinhVien/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVien = await _sinhVienService.GetByIdAsync(id.Value);
        if (sinhVien == null)
        {
            return NotFound();
        }

        var lopList = await _sinhVienService.GetLopSelectListAsync(sinhVien.LopId);
        return View(SinhVienFormViewModel.FromEntity(sinhVien, lopList));
    }

    // POST: SinhVien/Edit/5
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SinhVienFormViewModel model, IFormFile? avatarFile = null)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        await ValidateBusinessRulesAsync(model, excludeId: id, avatarFile);

        if (ModelState.IsValid)
        {
            string? newlySavedAvatarPath = null;
            try
            {
                var resolvedAvatar = avatarFile != null && avatarFile.Length > 0
                    ? (newlySavedAvatarPath = await _avatarStorageService.SaveAvatarFileAsync(avatarFile))
                    : (string.IsNullOrWhiteSpace(model.HinhAnh) ? null : model.HinhAnh.Trim());

                var (found, oldAvatarPath) = await _sinhVienService.UpdateAsync(id, model, resolvedAvatar);
                if (!found)
                {
                    if (newlySavedAvatarPath != null)
                    {
                        _avatarStorageService.DeleteAvatarFileIfLocal(newlySavedAvatarPath);
                    }
                    return NotFound();
                }

                if (!string.Equals(oldAvatarPath, resolvedAvatar, StringComparison.OrdinalIgnoreCase))
                {
                    _avatarStorageService.DeleteAvatarFileIfLocal(oldAvatarPath);
                }

                TempData["SuccessMessage"] = "Cập nhật thông tin Sinh viên thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (newlySavedAvatarPath != null)
                {
                    _avatarStorageService.DeleteAvatarFileIfLocal(newlySavedAvatarPath);
                }

                if (!await _sinhVienService.ExistsAsync(model.Id))
                {
                    return NotFound();
                }

                throw;
            }
            catch
            {
                if (newlySavedAvatarPath != null)
                {
                    _avatarStorageService.DeleteAvatarFileIfLocal(newlySavedAvatarPath);
                }
                throw;
            }
        }

        model.LopList = await _sinhVienService.GetLopSelectListAsync(model.LopId);
        return View(model);
    }

    // GET: SinhVien/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var sinhVien = await _sinhVienService.GetDetailsAsync(id.Value);
        if (sinhVien == null)
        {
            return NotFound();
        }

        return View(sinhVien);
    }

    // POST: SinhVien/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (deleted, oldAvatarPath) = await _sinhVienService.DeleteAsync(id);
        if (deleted)
        {
            _avatarStorageService.DeleteAvatarFileIfLocal(oldAvatarPath);
            TempData["SuccessMessage"] = "Xóa Sinh viên thành công.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateBusinessRulesAsync(SinhVienFormViewModel model, int? excludeId, IFormFile? avatarFile)
    {
        if (!string.IsNullOrWhiteSpace(model.MaSV) && await _sinhVienService.MaSVExistsAsync(model.MaSV, excludeId))
        {
            ModelState.AddModelError(nameof(SinhVienFormViewModel.MaSV), "Mã sinh viên này đã tồn tại.");
        }

        if (!string.IsNullOrWhiteSpace(model.Email) && await _sinhVienService.EmailExistsAsync(model.Email, excludeId))
        {
            ModelState.AddModelError(nameof(SinhVienFormViewModel.Email), "Email này đã được sử dụng bởi sinh viên khác.");
        }

        if (model.DiemTrungBinh < 0.0 || model.DiemTrungBinh > 10.0)
        {
            ModelState.AddModelError(nameof(SinhVienFormViewModel.DiemTrungBinh), "Điểm trung bình phải từ 0.0 đến 10.0.");
        }

        if (!await _sinhVienService.LopExistsAsync(model.LopId))
        {
            ModelState.AddModelError(nameof(SinhVienFormViewModel.LopId), "Vui lòng chọn Lớp học hợp lệ.");
        }

        if (avatarFile != null && avatarFile.Length > 0)
        {
            var fileError = _avatarStorageService.ValidateAvatarFile(avatarFile);
            if (fileError != null)
            {
                ModelState.AddModelError(nameof(SinhVienFormViewModel.HinhAnh), fileError);
            }
        }
        else
        {
            var urlError = _avatarStorageService.ValidateAvatarUrl(model.HinhAnh);
            if (urlError != null)
            {
                ModelState.AddModelError(nameof(SinhVienFormViewModel.HinhAnh), urlError);
            }
        }
    }
}
