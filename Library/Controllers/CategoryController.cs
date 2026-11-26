using Library.Data;
using Library.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers
{
    public class CategoryController : Controller
    {
        private readonly LibraryContext _context;

        public CategoryController(LibraryContext context)
        {
            _context = context;
        }


        // GET: Category
        public async Task<IActionResult> Index(string? searchString, string? parentCode, int page = 1, int pageSize = 10)
        {
            // Giới hạn tham số phân trang
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            // Lấy danh mục chưa bị xóa
            var query = _context.Categories
                .Include(c => c.Books.Where(b => b.DeletedAt == null))
                .Where(c => c.DeletedAt == null);

            // Tìm kiếm trên toàn bộ dữ liệu trước khi phân trang
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                searchString = searchString.Trim();

                query = query.Where(c =>
                    c.Name.Contains(searchString) ||
                    c.DDCCode.ToString().Contains(searchString));
            }

            // Lọc theo mã danh mục cha nếu có chọn
            if (!string.IsNullOrWhiteSpace(parentCode))
            {
                query = query.Where(c =>
                    c.DDCCode.ToString() == parentCode ||
                    (c.ParentCode != null &&
                     c.ParentCode.Value.ToString() == parentCode));
            }

            // Đếm sau khi tìm kiếm và lọc
            var totalItems = await query.CountAsync();

            // Nếu trang hiện tại vượt quá tổng số trang, quay về trang cuối
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // Chỉ phân trang sau khi đã lọc dữ liệu
            var categories = await query
                .OrderBy(c => c.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // Danh sách đầy đủ để hiển thị tên danh mục cha và dropdown
            ViewBag.AllCategories = await _context.Categories
                .Where(c => c.DeletedAt == null)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.SearchString = searchString;
            ViewBag.ParentCode = parentCode;

            ViewBag.Pagination = new PaginationViewModel
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems
            };

            return View(categories);
        }


        // GET: Category/Create
        public async Task<IActionResult> Create(int? ParentCode)
        {
            await LoadParentCategories();

            var category = new Category();

            if (ParentCode.HasValue)
            {
                category.ParentCode = ParentCode.Value;
            }

            return View(category);
        }

        // POST: Category/Create

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (ModelState.IsValid)
            {
                category.CreatedAt = DateTime.Now;
                category.UpdatedAt = DateTime.Now;

                _context.Categories.Add(category);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadParentCategories();
            return View(category);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .Include(c => c.Books)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // GET: Category/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null);

            if (category == null)
            {
                return NotFound();
            }

            await LoadParentCategories(category.Id);

            return View(category);
        }

        private async Task LoadParentCategories(int? excludeId = null)
        {
            var query = _context.Categories
                .Where(c => c.DeletedAt == null);

            if (excludeId.HasValue)
            {
                query = query.Where(c => c.Id != excludeId.Value);
            }

            var categories = await query
                .OrderBy(c => c.Id)
                .ToListAsync();

            ViewBag.ParentCategories = categories
                .Select(c => new SelectListItem
                {
                    Value = c.DDCCode.ToString(),
                    Text = $"{c.DDCCode} - {c.Name}"
                })
                .ToList();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.Id)
            {
                return NotFound();
            }

            var existingCategory = await _context.Categories
                .FirstOrDefaultAsync(c => c.Id == id && c.DeletedAt == null);

            if (existingCategory == null)
            {
                return NotFound();
            }

            // Nếu dữ liệu không hợp lệ, nạp lại dropdown danh mục cha
            if (!ModelState.IsValid)
            {
                await LoadParentCategories(category.Id);
                return View(category);
            }

            try
            {
                // Cập nhật thông tin được phép chỉnh sửa
                existingCategory.Name = category.Name;
                existingCategory.DDCCode = category.DDCCode;
                existingCategory.ParentCode = category.ParentCode;
                existingCategory.UpdatedAt = DateTime.Now;

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Categories.Any(e => e.Id == category.Id))
                {
                    return NotFound();
                }

                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories
                .Include(c => c.Books.Where(b => b.DeletedAt == null))
                .FirstOrDefaultAsync(c =>
                    c.Id == id && c.DeletedAt == null);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
            {
                return NotFound();
            }

            category.DeletedAt = DateTime.Now;
            category.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
