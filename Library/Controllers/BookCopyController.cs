
using Library.Data;
using Library.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers
{
public class BookCopyController : Controller
{
    private readonly LibraryContext _context;

    public BookCopyController(LibraryContext context)
    {
        _context = context;
    }

    // GET: BookCopy/Edit/1
    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var bookCopy = await _context.BookCopies
            .Include(bc => bc.Book)
            .FirstOrDefaultAsync(bc => bc.Id == id);

        if (bookCopy == null)
        {
            return NotFound();
        }

        return View(bookCopy);
    }

    // POST: BookCopy/Edit/1
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,ShelfCode")] BookCopy bookCopy)
    {
        if (id != bookCopy.Id)
        {
            return NotFound();
        }

        var existingCopy = await _context.BookCopies
            .FirstOrDefaultAsync(bc => bc.Id == id);

        if (existingCopy == null)
        {
            return NotFound();
        }

        // Chỉ cập nhật vị trí kệ
        existingCopy.ShelfCode = bookCopy.ShelfCode?.Trim();

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Cập nhật vị trí kệ thành công.";

        return RedirectToAction(
            "Details",
            "Book",
            new { id = existingCopy.BookId });
    }

    // GET: BookCopy/PrintBarcode/1
    public async Task<IActionResult> PrintBarcode(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var bookCopy = await _context.BookCopies
            .Include(bc => bc.Book)
            .FirstOrDefaultAsync(bc => bc.Id == id);

        if (bookCopy == null)
        {
            return NotFound();
        }

        return View(bookCopy);
    }

    public async Task<IActionResult> PrintAllBarcodes(int bookId)
    {
        var bookCopies = await _context.BookCopies
            .Include(bc => bc.Book)
            .Where(bc => bc.BookId == bookId)
            .OrderBy(bc => bc.Id)
            .AsNoTracking()
            .ToListAsync();

        if (!bookCopies.Any())
        {
            // Vẫn kiểm tra đầu sách có tồn tại hay không
            var bookExists = await _context.Books
                .AnyAsync(b => b.Id == bookId);

            if (!bookExists)
                return NotFound();

            ViewBag.BookTitle = "Sách chưa có bản sao";
        }

        ViewBag.BookId = bookId;

        return View(bookCopies);
    }
}
}
