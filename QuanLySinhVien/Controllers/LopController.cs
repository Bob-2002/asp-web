using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySinhVien.Services;
using QuanLySinhVien.ViewModels;

namespace QuanLySinhVien.Controllers;

[Authorize]
public class LopController : Controller
{
    private readonly ILopService _lopService;
    private readonly ILogger<LopController> _logger;

    public LopController(ILopService lopService, ILogger<LopController> logger)
    {
        _lopService = lopService;
        _logger = logger;
    }

    // GET: Lop
    public async Task<IActionResult> Index()
    {
        var lops = await _lopService.GetAllSummariesAsync();
        return View(lops);
    }

    // GET: Lop/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetDetailsAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        return View(lop);
    }

    // GET: Lop/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        var model = new LopFormViewModel
        {
            KhoaList = await _lopService.GetKhoaSelectListAsync()
        };
        return View(model);
    }

    // POST: Lop/Create
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LopFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.MaLop) && await _lopService.MaLopExistsAsync(model.MaLop))
        {
            ModelState.AddModelError(nameof(LopFormViewModel.MaLop), "Mã lớp này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            await _lopService.CreateAsync(model);
            TempData["SuccessMessage"] = "Thêm mới Lớp học thành công.";
            return RedirectToAction(nameof(Index));
        }

        model.KhoaList = await _lopService.GetKhoaSelectListAsync(model.KhoaId);
        return View(model);
    }

    // GET: Lop/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetByIdAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        var khoaList = await _lopService.GetKhoaSelectListAsync(lop.KhoaId);
        return View(LopFormViewModel.FromEntity(lop, khoaList));
    }

    // POST: Lop/Edit/5
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LopFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(model.MaLop) && await _lopService.MaLopExistsAsync(model.MaLop, excludeId: id))
        {
            ModelState.AddModelError(nameof(LopFormViewModel.MaLop), "Mã lớp này đã tồn tại.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                var updated = await _lopService.UpdateAsync(id, model);
                if (!updated)
                {
                    return NotFound();
                }

                TempData["SuccessMessage"] = "Cập nhật thông tin Lớp học thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _lopService.ExistsAsync(model.Id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        model.KhoaList = await _lopService.GetKhoaSelectListAsync(model.KhoaId);
        return View(model);
    }

    // GET: Lop/Delete/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lop = await _lopService.GetDetailsAsync(id.Value);
        if (lop == null)
        {
            return NotFound();
        }

        return View(lop);
    }

    // POST: Lop/Delete/5
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await _lopService.HasStudentsAsync(id))
        {
            TempData["ErrorMessage"] = "Không thể xóa Lớp vì đang có Sinh viên đang học. Vui lòng chuyển sinh viên sang lớp khác trước.";
            return RedirectToAction(nameof(Index));
        }

        if (await _lopService.DeleteAsync(id))
        {
            TempData["SuccessMessage"] = "Xóa Lớp thành công.";
        }

        return RedirectToAction(nameof(Index));
    }
}
