using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Controllers;

[Authorize]
public class KhoaController : Controller
{
    private readonly IKhoaService _khoaService;
    private readonly ILogger<KhoaController> _logger;

    public KhoaController(IKhoaService khoaService, ILogger<KhoaController> logger)
    {
        _khoaService = khoaService;
        _logger = logger;
    }

    // GET: Khoa
    public async Task<IActionResult> Index()
    {
        var khoas = await _khoaService.GetAllSummariesAsync();
        return View(khoas);
    }

    // GET: Khoa/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var khoa = await _khoaService.GetDetailsAsync(id.Value);
        if (khoa == null)
        {
            return NotFound();
        }

        return View(khoa);
    }

    // GET: Khoa/Create
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View(new KhoaFormViewModel());
    }

    // POST: Khoa/Create
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KhoaFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.MaKhoa) && await _khoaService.MaKhoaExistsAsync(model.MaKhoa))
        {
            ModelState.AddModelError(nameof(KhoaFormViewModel.MaKhoa), "Mã khoa này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            await _khoaService.CreateAsync(model);
            TempData["SuccessMessage"] = "Thêm mới Khoa thành công.";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    // GET: Khoa/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var khoa = await _khoaService.GetByIdAsync(id.Value);
        if (khoa == null)
        {
            return NotFound();
        }

        return View(KhoaFormViewModel.FromEntity(khoa));
    }

    // POST: Khoa/Edit/5
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, KhoaFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(model.MaKhoa) && await _khoaService.MaKhoaExistsAsync(model.MaKhoa, excludeId: id))
        {
            ModelState.AddModelError(nameof(KhoaFormViewModel.MaKhoa), "Mã khoa này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                var updated = await _khoaService.UpdateAsync(id, model);
                if (!updated)
                {
                    return NotFound();
                }

                TempData["SuccessMessage"] = "Cập nhật thông tin Khoa thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _khoaService.ExistsAsync(model.Id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        return View(model);
    }

    // GET: Khoa/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var khoa = await _khoaService.GetDetailsAsync(id.Value);
        if (khoa == null)
        {
            return NotFound();
        }

        return View(khoa);
    }

    // POST: Khoa/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _khoaService.HasClassesAsync(id))
        {
            TempData["ErrorMessage"] = "Không thể xóa Khoa vì đang có Lớp học trực thuộc. Vui lòng chuyển hoặc xóa các lớp trước.";
            return RedirectToAction(nameof(Index));
        }

        if (await _khoaService.DeleteAsync(id))
        {
            TempData["SuccessMessage"] = "Xóa Khoa thành công.";
        }

        return RedirectToAction(nameof(Index));
    }
}
