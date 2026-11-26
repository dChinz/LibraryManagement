using Library.Data;
using Library.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers
{
    public class BookController : Controller
    {
    private readonly LibraryContext _context;

    public BookController(LibraryContext context)
    {
        _context = context;
    }

    // GET: BOOKS
    public async Task<IActionResult> Index(
        int page = 1,
        int pageSize = 10,
        int? categoryId = null,
        string? searchString = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var booksQuery = _context.Books
            .Include(b => b.Category)
            .Where(b => b.DeletedAt == null);

        // Lọc sách theo danh mục
        if (categoryId.HasValue)
        {
            booksQuery = booksQuery
                .Where(b => b.CategoryId == categoryId.Value);
        }

        // Tìm kiếm toàn bộ dữ liệu theo tên sách, tác giả, ISBN
        if (!string.IsNullOrWhiteSpace(searchString))
        {
            string keyword = searchString.Trim();

            booksQuery = booksQuery.Where(b =>
                b.Title.Contains(keyword) ||
                (b.Author != null && b.Author.Contains(keyword)) ||
                b.Isbn.Contains(keyword));
        }

        // Sắp xếp theo ID giảm dần
        booksQuery = booksQuery.OrderByDescending(b => b.Id);

        // Đếm số sách sau khi lọc và tìm kiếm
        var totalItems = await booksQuery.CountAsync();

        var totalPages = (int)Math.Ceiling(
            (double)totalItems / pageSize
        );

        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        // Phân trang sau khi tìm kiếm
        var books = await booksQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Pagination = new PaginationViewModel
        {
            CurrentPage = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            RouteValues = new Dictionary<string, string?>
            {
                ["searchString"] = searchString,
                ["categoryId"] = categoryId?.ToString()
            }
        };

        ViewBag.CategoryId = categoryId;
        ViewBag.SearchString = searchString;

        return View(books);
    }

    // GET: BOOKS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Books
            .Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null)
        {
            return NotFound();
        }

        // Lấy danh sách bản sao thuộc đầu sách này
        ViewBag.BookCopies = await _context.BookCopies
            .Where(bc => bc.BookId == book.Id)
            .OrderBy(bc => bc.CopyId)
            .ToListAsync();

        return View(book);
    }

    // GET: BOOKS/Create
    public IActionResult Create()
    {
        var categories = _context.Categories
            .Where(c => c.DeletedAt == null)
            .OrderBy(c => c.DDCCode)
            .Select(c => new
            {
                c.Id,
                DisplayName = c.DDCCode + " - " + c.Name
            })
            .ToList();

        ViewBag.CategoryId = new SelectList(categories, "Id", "DisplayName");
        return View();
    }

    // POST: BOOKS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Book book)
    {
        // 1. Kiểm tra trùng mã ISBN
        if (!string.IsNullOrWhiteSpace(book.Isbn))
        {
            bool isbnExists = await _context.Books
                .AnyAsync(b => b.Isbn == book.Isbn.Trim() && b.DeletedAt == null);

            if (isbnExists)
            {
                ModelState.AddModelError(nameof(book.Isbn), "Mã ISBN này đã tồn tại trong hệ thống.");
            }
        }

        if (ModelState.IsValid)
        {
            // 2. Xử lý upload ảnh bìa
            if (book.CoverImage != null && book.CoverImage.Length > 0)
            {
                book.CoverImagePath = await SaveCoverImageAsync(book.CoverImage);
            }

            // 3. Gán thông tin thời gian và trạng thái ban đầu cho Đầu sách
            book.AvailableCopies = book.TotalCopies;
            book.CreatedAt = DateTime.Now;
            book.UpdatedAt = DateTime.Now;
            book.DeletedAt = null;


            _context.Add(book);
            await _context.SaveChangesAsync();


            // 4. BỔ SUNG: Tự động sinh danh sách Bản sao (BookCopy) kèm Mã vạch và Ký hiệu xếp giá
            int totalCopies = book.TotalCopies ?? 1; // Lấy tổng số lượng thủ thư nhập vào giao diện

            // Tạo Ký hiệu xếp giá mẫu (Ví dụ: Lấy ID Thể loại + Chữ cái đầu của Tác giả & Tên sách)
            var category = await _context.Categories.FindAsync(book.CategoryId);
            string categoryCode = category != null ? category.DDCCode : "000";
            string authorCode = GenerateCutterCode(book.Author);
            string titleInitial = !string.IsNullOrEmpty(book.Title) ? book.Title.Substring(0, 1).ToLower() : "X";

            string callNumber = $"{categoryCode} {authorCode}{titleInitial}";

            for (int i = 1; i <= totalCopies; i++)
            {
                // Cấu trúc Mã vạch / Copy ID: LIB - Năm hiện tại - ID Đầu sách (4 chữ số) - Số thứ tự cuốn (2 chữ số)
                // Ví dụ: LIB-2026-0015-01
                var copyId = $"LIB-{DateTime.Now.Year}-{book.Id:D4}-{i:D2}";

                var bookCopy = new BookCopy
                {
                    CopyId = copyId,
                    BookId = book.Id,
                    ShelfCode = "Kệ chính - Chưa phân kho", // Giá trị mặc định, thủ thư có thể cập nhật sau
                    CallNumber = callNumber,
                    Status = BookCopyStatus.AVAILABLE, // Trạng thái ban đầu: Sẵn sàng cho mượn
                    CreatedAt = DateTime.Now
                };

                _context.BookCopies.Add(bookCopy);
            }

            // Lưu toàn bộ danh sách bản sao vừa tạo xuống CSDL
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(book);
    }

    private static async Task<string> SaveCoverImageAsync(IFormFile coverImage)
    {
        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(coverImage.FileName)}";
        var folderPath = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "images",
            "books");

        Directory.CreateDirectory(folderPath);

        var filePath = Path.Combine(folderPath, fileName);
        await using var stream = new FileStream(filePath, FileMode.Create);
        await coverImage.CopyToAsync(stream);

        return $"/images/books/{fileName}";
    }

    private static string GenerateCutterCode(string? authorName)
    {
        if (string.IsNullOrWhiteSpace(authorName)) return "X99";

        // Lấy họ của tác giả (thường là từ đầu tiên) và viết hoa
        var nameParts = authorName.Trim().Split(' ');
        string lastName = nameParts[nameParts.Length - 1].ToUpper(); // Lấy tên hoặc họ chính

        char firstLetter = lastName[0]; // Chữ cái đầu tiên (Ví dụ: N trong Nguyễn)
        string cutterNumbers = "";

        // Dịch các chữ cái tiếp theo theo bảng quy tắc trong ảnh của bạn
        for (int i = 1; i < lastName.Length && i < 4; i++) // Lấy tối đa 3 ký tự tiếp theo
        {
            char c = char.ToLower(lastName[i]);
            if (c >= 'a' && c <= 'd') cutterNumbers += "3";
            else if (c >= 'e' && c <= 'h') cutterNumbers += "4";
            else if (c >= 'i' && c <= 'l') cutterNumbers += "5";
            else if (c >= 'm' && c <= 'o') cutterNumbers += "6";
            else if (c >= 'p' && c <= 's') cutterNumbers += "7";
            else if (c >= 't' && c <= 'v') cutterNumbers += "8";
            else if (c >= 'w' && c <= 'z') cutterNumbers += "9";
        }

        // Nếu họ quá ngắn không đủ chữ cái, bù thêm số 0
        if (cutterNumbers.Length < 2) cutterNumbers = cutterNumbers.PadRight(2, '0');

        return $"{firstLetter}{cutterNumbers}"; // Kết quả trả về dạng: N58, T69,...
    }

    // GET: BOOKS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Books.FindAsync(id);

        if (book == null)
        {
            return NotFound();
        }

        var categories = await _context.Categories
            .Where(c => c.DeletedAt == null)
            .OrderBy(c => c.DDCCode)
            .Select(c => new
            {
                c.Id,
                DisplayName = c.DDCCode + " - " + c.Name
            })
            .ToListAsync();

        ViewBag.CategoryId = new SelectList(
            categories,
            "Id",
            "DisplayName",
            book.CategoryId
        );

        return View(book);
    }

    // POST: BOOKS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, Book book)
    {
        if (id != book.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                if (book.CoverImage != null && book.CoverImage.Length > 0)
                {
                    book.CoverImagePath = await SaveCoverImageAsync(book.CoverImage);
                }

                book.UpdatedAt = DateTime.Now;

                _context.Update(book);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BookExists(book.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        ViewBag.CategoryId = new SelectList(_context.Categories, "Id", "Name");
        return View(book);
    }

    // GET: BOOKS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Books
            .Include(b => b.Category)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var book = await _context.Books.FindAsync(id);
        if (book == null)
        {
            return NotFound();
        }

        book.DeletedAt = DateTime.Now;
        book.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool BookExists(int? id)
    {
        return _context.Books.Any(e => e.Id == id);
    }
    }
}
