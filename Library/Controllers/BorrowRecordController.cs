using Library.Data;
using Library.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Library.Controllers
{
public class BorrowRecordController : Controller
{
    private readonly LibraryContext _context;

    public BorrowRecordController(LibraryContext context)
    {
        _context = context;
    }

    // GET: BORROWRECORDS

    public async Task<IActionResult> Index(int? memberId, int borrowPage = 1, int returnedPage = 1, int pageSize = 10, string? searchString = null, string? borrowingStatus = null, string? returnedStatus = null)
    {
        borrowPage = Math.Max(1, borrowPage);
        returnedPage = Math.Max(1, returnedPage);
        pageSize = Math.Clamp(pageSize, 1, 100);

        string keyword = searchString?.Trim() ?? "";

        // Chuẩn hóa trạng thái lọc
        borrowingStatus = borrowingStatus?.Trim().ToUpperInvariant();
        returnedStatus = returnedStatus?.Trim().ToUpperInvariant();

        if (borrowingStatus != "BORROWING" &&
            borrowingStatus != "OVERDUE")
        {
            borrowingStatus = "";
        }

        if (returnedStatus != "RETURNED" &&
            returnedStatus != "CANCELLED")
        {
            returnedStatus = "";
        }

        // Lưu trạng thái lọc để hiển thị lại trên giao diện
        ViewBag.BorrowingStatus = borrowingStatus;
        ViewBag.ReturnedStatus = returnedStatus;

        if (memberId.HasValue)
        {
            ViewBag.CurrentMember = await _context.Members
                .FindAsync(memberId.Value);
        }

        // =====================================================
        // BẢNG 1: ĐANG MƯỢN + QUÁ HẠN
        // =====================================================

        var borrowingQuery = _context.BorrowRecords
            .Include(b => b.Member)
            .Include(b => b.BookCopy)
                .ThenInclude(bc => bc.Book)
            .Where(b =>
                b.Status == BookStatus.BORROWING ||
                b.Status == BookStatus.OVERDUE);

        // Lọc theo độc giả
        if (memberId.HasValue)
        {
            borrowingQuery = borrowingQuery
                .Where(b => b.MemberId == memberId.Value);
        }

        // Tìm kiếm trên toàn bộ lượt mượn
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            borrowingQuery = borrowingQuery.Where(b =>
                (b.Member != null &&
                    b.Member.FullName.Contains(keyword)) ||

                (b.BookCopy != null &&
                    (
                        b.BookCopy.CopyId.Contains(keyword) ||
                        (b.BookCopy.Book != null &&
                            (
                                b.BookCopy.Book.Title.Contains(keyword) ||
                                b.BookCopy.Book.Isbn.Contains(keyword) ||
                                (b.BookCopy.Book.Author != null &&
                                    b.BookCopy.Book.Author.Contains(keyword))
                            ))
                    ))
            );
        }

        // Lọc trạng thái TRƯỚC KHI đếm và phân trang
        if (borrowingStatus == "BORROWING")
        {
            borrowingQuery = borrowingQuery
                .Where(b => b.Status == BookStatus.BORROWING);
        }
        else if (borrowingStatus == "OVERDUE")
        {
            borrowingQuery = borrowingQuery
                .Where(b => b.Status == BookStatus.OVERDUE);
        }

        borrowingQuery = borrowingQuery
            .OrderByDescending(b => b.Id);

        // Tổng số lượt sau khi áp dụng mọi điều kiện lọc
        var borrowingTotalItems = await borrowingQuery.CountAsync();

        var borrowingTotalPages = (int)Math.Ceiling(
            (double)borrowingTotalItems / pageSize);

        if (borrowingTotalPages > 0 && borrowPage > borrowingTotalPages)
        {
            borrowPage = borrowingTotalPages;
        }

        var borrowingRecords = await borrowingQuery
            .Skip((borrowPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();


        // =====================================================
        // BẢNG 2: ĐÃ TRẢ + ĐÃ HỦY
        // =====================================================

        var returnedQuery = _context.BorrowRecords
            .Include(b => b.Member)
            .Include(b => b.BookCopy)
                .ThenInclude(bc => bc.Book)
            .Where(b =>
                b.Status == BookStatus.RETURNED ||
                b.Status == BookStatus.CANCELLED ||
                b.Status == BookStatus.LOST
            );

        // Lọc theo độc giả
        if (memberId.HasValue)
        {
            returnedQuery = returnedQuery
                .Where(b => b.MemberId == memberId.Value);
        }

        // Tìm kiếm trên toàn bộ lượt mượn
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            returnedQuery = returnedQuery.Where(b =>
                (b.Member != null &&
                    b.Member.FullName.Contains(keyword)) ||

                (b.BookCopy != null &&
                    (
                        b.BookCopy.CopyId.Contains(keyword) ||
                        (b.BookCopy.Book != null &&
                            (
                                b.BookCopy.Book.Title.Contains(keyword) ||
                                b.BookCopy.Book.Isbn.Contains(keyword) ||
                                (b.BookCopy.Book.Author != null &&
                                    b.BookCopy.Book.Author.Contains(keyword))
                            ))
                    ))
            );
        }

        // Lọc trạng thái TRƯỚC KHI đếm và phân trang
        if (returnedStatus == "RETURNED")
        {
            returnedQuery = returnedQuery
                .Where(b => b.Status == BookStatus.RETURNED);
        }
        else if (returnedStatus == "CANCELLED")
        {
            returnedQuery = returnedQuery
                .Where(b => b.Status == BookStatus.CANCELLED);
        }

        returnedQuery = returnedQuery
            .OrderByDescending(b => b.UpdatedAt);

        var returnedTotalItems = await returnedQuery.CountAsync();

        var returnedTotalPages = (int)Math.Ceiling(
            (double)returnedTotalItems / pageSize);

        if (returnedTotalPages > 0 && returnedPage > returnedTotalPages)
        {
            returnedPage = returnedTotalPages;
        }

        var returnedRecords = await returnedQuery
            .Skip((returnedPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();


        // =====================================================
        // TIỀN PHẠT
        // =====================================================

        var fines = await _context.Fines
            .Include(f => f.BorrowRecord)
            .ToListAsync();

        ViewBag.Fines = fines;

        var finePerDay = await _context.FinePerDays
            .OrderByDescending(f => f.UpdatedAt)
            .FirstOrDefaultAsync();

        if (finePerDay == null)
        {
            finePerDay = new FinePerDay
            {
                Price = 5000,
                UpdatedAt = DateTime.Now
            };

            _context.FinePerDays.Add(finePerDay);
            await _context.SaveChangesAsync();
        }

        ViewBag.FinePerDay = finePerDay.Price;


        // =====================================================
        // PHÂN TRANG BẢNG 1
        // =====================================================

        ViewBag.BorrowingPagination = new PaginationViewModel
        {
            CurrentPage = borrowPage,
            PageSize = pageSize,
            TotalItems = borrowingTotalItems,
            PageParameter = "borrowPage",
            RouteValues = new Dictionary<string, string?>
            {
                ["returnedPage"] = returnedPage.ToString(),
                ["memberId"] = memberId?.ToString(),
                ["searchString"] = keyword,
                ["borrowingStatus"] = borrowingStatus,
                ["returnedStatus"] = returnedStatus
            }
        };


        // =====================================================
        // PHÂN TRANG BẢNG 2
        // =====================================================

        ViewBag.ReturnedPagination = new PaginationViewModel
        {
            CurrentPage = returnedPage,
            PageSize = pageSize,
            TotalItems = returnedTotalItems,
            PageParameter = "returnedPage",
            RouteValues = new Dictionary<string, string?>
            {
                ["borrowPage"] = borrowPage.ToString(),
                ["memberId"] = memberId?.ToString(),
                ["searchString"] = keyword,
                ["borrowingStatus"] = borrowingStatus,
                ["returnedStatus"] = returnedStatus
            }
        };


        // =====================================================
        // DỮ LIỆU GỬI SANG VIEW
        // =====================================================

        ViewBag.BorrowingRecords = borrowingRecords;
        ViewBag.ReturnedRecords = returnedRecords;
        ViewBag.SearchString = keyword;

        return View();
    }


    // GET: BORROWRECORDS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var borrowrecord = await _context.BorrowRecords
            .Include(b => b.Member)
            .Include(c => c.BookCopy)
            .ThenInclude(bc => bc.Book)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (borrowrecord == null)
        {
            return NotFound();
        }

        return View(borrowrecord);
    }

    public async Task LoadData()
    {
        var today = DateTime.Today;
        var members = await _context.Members
            .Where(m => m.DeletedAt == null && m.Status == MemberStatus.ACTIVE)
            .Select(m => new
            {
                m.Id,
                m.MemberCode,
                m.FullName,
                m.Email,
                m.Phone,
                m.Address,
                m.Status,
                BorrowingCount = m.BorrowRecords.Count(br =>
                    br.Status == BookStatus.BORROWING && br.DueDate >= today),
                OverdueCount = m.BorrowRecords.Count(br =>
                    br.Status == BookStatus.OVERDUE ||
                    (br.Status == BookStatus.BORROWING && br.DueDate < today))
            })
            .ToListAsync();

        ViewBag.Members = members;

        var books = await _context.Books
            .Where(b => b.DeletedAt == null && b.AvailableCopies > 0)
            .Select(b => new
            {
                Id = b.Id,
                DisplayName = b.Isbn + " - " + b.Title,

                AvailableCopyId = b.BookCopies
                    .Where(bc => bc.Status.ToString() == "AVAILABLE")
                    .OrderBy(bc => bc.Id)
                    .Select(bc => bc.CopyId)
                    .FirstOrDefault()
            })
            .ToListAsync();

        ViewBag.Books = books;
    }

    // GET: BORROWRECORDS/Create
    public async Task<IActionResult> Create()
    {
        await LoadData();

        return View(new BorrowRecord
        {
            DueDate = DateTime.Today.AddDays(14)
        });
    }

    // POST: BORROWRECORDS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    // POST: BorrowRecords/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BorrowRecord borrowrecord, List<int> BookIds, int? selectedMemberId)
    {
        // Nạp lại dữ liệu cho View nếu cần trả về trang Create
        await LoadData();

        borrowrecord.MemberId = selectedMemberId.GetValueOrDefault();

        // Mã phiếu được tạo phía server, không được gửi từ form.
        ModelState.Remove(nameof(BorrowRecord.BorrowCode));

        // Loại bỏ ID trùng lặp
        BookIds = BookIds?
            .Where(id => id > 0)
            .Distinct()
            .ToList() ?? new List<int>();

        // Kiểm tra sách được chọn
        if (BookIds.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Vui lòng chọn ít nhất một cuốn sách.");
        }

        // Kiểm tra ngày hẹn trả
        if (borrowrecord.DueDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(nameof(borrowrecord.DueDate), "Ngày hẹn trả không được trước ngày hiện tại.");
        }

        // Kiểm tra độc giả được chọn có tồn tại và đang hoạt động
        var member = selectedMemberId.HasValue
            ? await _context.Members.FirstOrDefaultAsync(m =>
                m.Id == selectedMemberId.Value &&
                m.DeletedAt == null &&
                m.Status == MemberStatus.ACTIVE)
            : null;

        if (member == null)
        {
            ModelState.AddModelError(nameof(borrowrecord.MemberId), "Vui lòng chọn độc giả.");
        }
        else
        {
            var hasOverdueBooks = await _context.BorrowRecords.AnyAsync(br =>
                br.MemberId == member.Id &&
                (br.Status == BookStatus.OVERDUE ||
                 (br.Status == BookStatus.BORROWING && br.DueDate < DateTime.Today)));

            if (hasOverdueBooks)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Độc giả đang có sách quá hạn, không thể tạo phiếu mượn mới.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadData();
            return View(borrowrecord);
        }

        var now = DateTime.Now;

        // Lấy ID tiếp theo để tạo mã phiếu
        var lastId = await _context.BorrowRecords.Select(br => (int?)br.Id).MaxAsync() ?? 0;

        // Tạo phiếu mượn và cập nhật số lượng
        foreach (var bookId in BookIds)
        {
            // Lấy thông tin sách
            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == bookId);

            if (book == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Không tìm thấy sách có ID {bookId}.");

                await LoadData();
                return View(borrowrecord);
            }

            // Lấy bản sao sách đang có sẵn
            var bookCopy = await _context.BookCopies
                .FirstOrDefaultAsync(bc =>
                    bc.BookId == bookId &&
                    bc.Status == BookCopyStatus.AVAILABLE);

            if (bookCopy == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Sách '{book.Title}' hiện không còn bản sao có sẵn.");

                await LoadData();
                return View(borrowrecord);
            }

            // Cập nhật trạng thái bản sao
            bookCopy.Status = BookCopyStatus.BORROWING;

            // Tạo phiếu mượn
            var borrow = new BorrowRecord
            {
                MemberId = borrowrecord.MemberId,
                BookCopyId = bookCopy.Id,

                BorrowCode = $"BR-{now.Year}-{++lastId:D4}",

                BorrowDate = now,
                DueDate = borrowrecord.DueDate,
                ReturnDate = null,

                Status = BookStatus.BORROWING,

                Note = borrowrecord.Note,

                CreatedAt = now,
                UpdatedAt = now
            };

            _context.BorrowRecords.Add(borrow);

            // Cập nhật số lượng sách còn có thể mượn
            if (book.AvailableCopies.HasValue)
            {
                book.AvailableCopies = Math.Max(0, book.AvailableCopies.Value - 1);
            }
        }

        try
        {
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Tạo phiếu mượn thành công.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Đã xảy ra lỗi khi tạo phiếu mượn. Vui lòng thử lại.");

            await LoadData();
            return View(borrowrecord);
        }
    }

    // GET: BORROWRECORDS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        ViewBag.MemberId = new SelectList(
            await _context.Members
            .Where(m => m.DeletedAt == null)
            .ToListAsync(),
            "Id", "FullName"
            );

        ViewBag.BookId = new SelectList(
            await _context.Books
            .Where(m => m.DeletedAt == null)
            .ToListAsync(),
            "Id", "Title"
            );

        var borrowrecord = await _context.BorrowRecords.FindAsync(id);
        if (borrowrecord == null)
        {
            return NotFound();
        }
        return View(borrowrecord);
    }

    // POST: BORROWRECORDS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,MemberId,BookId,BorrowDate,DueDate,ReturnDate,Status,Note,CreatedAt,UpdatedAt")] BorrowRecord borrowrecord)
    {
        if (id != borrowrecord.Id)
        {
            return NotFound();
        }

        ViewBag.MemberId = new SelectList(
            await _context.Members
            .Where(m => m.DeletedAt == null)
            .ToListAsync(),
            "Id", "FullName"
            );

        ViewBag.BookId = new SelectList(
            await _context.Books
            .Where(m => m.DeletedAt == null)
            .ToListAsync(),
            "Id", "Title"
            );

        if (ModelState.IsValid)
        {
            try
            {
                borrowrecord.UpdatedAt = DateTime.Now;

                _context.Update(borrowrecord);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!BorrowRecordExists(borrowrecord.Id))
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
        return View(borrowrecord);
    }

    // POST: BORROWRECORDS/Cancel/5
    [HttpPost, ActionName("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Canncelled(int? id, string? reason)
    {
        if (id == null)
        {
            return NotFound();
        }

        // Kiểm tra lý do hủy
        reason = reason?.Trim();

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Vui lòng nhập lý do hủy phiếu.";
            return RedirectToAction(nameof(Index));
        }

        if (reason.Length > 500)
        {
            TempData["Error"] = "Lý do hủy không được vượt quá 500 ký tự.";
            return RedirectToAction(nameof(Index));
        }

        var borrowrecord = await _context.BorrowRecords
            .Include(b => b.BookCopy)
                .ThenInclude(bc => bc.Book)
            .FirstOrDefaultAsync(b => b.Id == id.Value);

        if (borrowrecord == null)
        {
            return NotFound();
        }

        if (borrowrecord.Status == BookStatus.CANCELLED)
        {
            TempData["Error"] = "Phiếu mượn này đã được hủy trước đó.";
            return RedirectToAction(nameof(Index));
        }

        // Chỉ cho phép hủy trong ngày lập phiếu
        if (borrowrecord.BorrowDate.Date != DateTime.Now.Date)
        {
            TempData["Error"] = "Chỉ được hủy phiếu trong ngày lập phiếu.";
            return RedirectToAction(nameof(Index));
        }

        // Chỉ hoàn kho nếu phiếu đang mượn hoặc quá hạn
        bool isBorrowing =
            borrowrecord.Status == BookStatus.BORROWING ||
            borrowrecord.Status == BookStatus.OVERDUE;

        if (isBorrowing)
        {
            var bookCopy = borrowrecord.BookCopy;

            if (bookCopy != null)
            {
                bookCopy.Status = BookCopyStatus.AVAILABLE;

                if (bookCopy.Book != null)
                {
                    int availableCopies = bookCopy.Book.AvailableCopies ?? 0;
                    int totalCopies = bookCopy.Book.TotalCopies ?? 0;

                    bookCopy.Book.AvailableCopies = Math.Min(
                        availableCopies + 1,
                        totalCopies
                    );
                }
            }
        }

        borrowrecord.Status = BookStatus.CANCELLED;
        borrowrecord.UpdatedAt = DateTime.Now;

        // Lưu lý do hủy
        borrowrecord.Note = string.IsNullOrWhiteSpace(borrowrecord.Note)
            ? $"Lý do hủy: {reason}"
            : $"{borrowrecord.Note}\nLý do hủy: {reason}";

        await _context.SaveChangesAsync();

        TempData["Success"] = "Hủy phiếu mượn thành công!";

        return RedirectToAction(nameof(Index));
    }

    private bool BorrowRecordExists(int? id)
    {
        return _context.BorrowRecords.Any(e => e.Id == id);
    }

    // POST: BorrowRecord/ConfirmReturn/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmReturn(int id)
    {
        var record = await _context.BorrowRecords
            .Include(bc => bc.BookCopy)
            .ThenInclude(b => b.Book)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            TempData["Error"] = "Không tìm thấy lượt mượn.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.Now;

        // Cập nhật lượt mượn.
        record.Status = BookStatus.RETURNED;
        record.ReturnDate = now;
        record.UpdatedAt = now;

        // Sách được trả về kho: tăng số lượng có thể cho mượn.
        record.BookCopy.Status = BookCopyStatus.AVAILABLE;
        record.BookCopy.Book.AvailableCopies++;

        await _context.SaveChangesAsync();

        // Kiểm tra khoản phạt của lượt mượn
        bool hasFine = await _context.Fines
            .AnyAsync(f => f.BorrowRecordId == record.Id);

        if (hasFine)
        {
            TempData["Success"] = "Trả sách thành công. Vui lòng kiểm tra khoản phạt.";

            return RedirectToAction("Index", "Fine", new
            {
                searchString = record.Id
            });
        }

        TempData["Success"] =
            "Xác nhận trả sách thành công. Không có khoản phạt.";

        return RedirectToAction(nameof(Index));
    }

    // POST: BorrowRecord/ConfirmLost/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmLost(int id)
    {
        var record = await _context.BorrowRecords
            .Include (bc => bc.BookCopy)
                .ThenInclude(b => b.Book)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            TempData["Error"] = "Không tìm thấy lượt mượn.";
            return RedirectToAction(nameof(Index));
        }

        // Không xử lý lại lượt mượn đã trả hoặc đã mất.
        if (record.Status != BookStatus.BORROWING
            && record.Status != BookStatus.OVERDUE)
        {
            TempData["Error"] =
                "Lượt mượn này đã được trả hoặc đã được xác nhận mất sách.";

            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.Now;

        // Cập nhật trạng thái lượt mượn.
        record.Status = BookStatus.LOST;
        record.UpdatedAt = now;
        record.Note = "Báo mất ngày: " + now.ToString("dd.MM/yyyy");

        if (record.BookCopy.Book.TotalCopies > 0)
        {
            record.BookCopy.Book.TotalCopies--;
        }

        record.BookCopy.Status = BookCopyStatus.LOST;
        record.BookCopy.UpdatedAt = now;

        await _context.SaveChangesAsync();

        // Kiểm tra khoản phạt của lượt mượn
        bool hasFine = await _context.Fines
            .AnyAsync(f => f.BorrowRecordId == record.Id);

        if (hasFine)
        {
            TempData["Success"] = "Đã xác nhận mất sách sách. Vui lòng kiểm tra khoản phạt.";

            return RedirectToAction("Index", "Fine", new
            {
                searchString = record.Id
            });
        }

        TempData["Success"] =
            "Đã xác nhận mất sách sách. Không có khoản phạt.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Extend(int id)
    {
        var record = await _context.BorrowRecords
            .FirstOrDefaultAsync(r => r.Id == id);

        if (record == null)
        {
            TempData["Error"] = "Không tìm thấy phiếu mượn.";
            return RedirectToAction(nameof(Index));
        }

        // Chỉ cho phép gia hạn phiếu đang mượn hoặc quá hạn
        if (record.Status != BookStatus.BORROWING &&
            record.Status != BookStatus.OVERDUE)
        {
            TempData["Error"] = "Phiếu mượn này không thể gia hạn.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.Now;

        // Gia hạn thêm 7 ngày từ hạn trả hiện tại
        record.DueDate = now.AddDays(7);
        record.Status = BookStatus.BORROWING;
        record.UpdatedAt = now;

        // Ghi chú lịch sử gia hạn
        record.Note = string.IsNullOrWhiteSpace(record.Note)
            ? $"Gia hạn ngày {now:dd/MM/yyyy}: +7 ngày"
            : record.Note + Environment.NewLine +
              $"Gia hạn ngày {now:dd/MM/yyyy}: +7 ngày";

        await _context.SaveChangesAsync();

        TempData["Success"] = "Gia hạn phiếu mượn thành công. Hạn trả mới: "
            + record.DueDate.ToString("dd/MM/yyyy");

        return RedirectToAction(nameof(Index));
    }
}
}
