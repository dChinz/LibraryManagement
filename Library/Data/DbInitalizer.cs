using Library.Models;
using Microsoft.EntityFrameworkCore;

namespace Library.Data
{
    public class DbInitalizer
    {
        public static void Initalizer(IServiceProvider serviceProvider)
        {
            using var context = new LibraryContext(
                serviceProvider.GetRequiredService<
                    DbContextOptions<LibraryContext>>());

            context.Database.EnsureCreated();

            // Không seed lại nếu database đã có thể loại.
            // Lưu ý: EnsureCreated không cập nhật schema hiện có.
            if (context.Categories.Any())
            {
                return;
            }

            DateTime now = DateTime.Now;

            // =========================================================
            // 1. SEED CATEGORY - PHÂN LOẠI DDC
            // =========================================================

            var categorySeeds = new (string Name, string DDCCode)[]
            {
                ("Văn học", "800"),
                ("Khoa học", "500"),
                ("Công nghệ thông tin", "004"),
                ("Kinh tế", "330"),
                ("Thiếu nhi", "028.5"),
                ("Lịch sử", "900"),
                ("Địa lý", "910"),
                ("Tâm lý học", "150"),
                ("Triết học", "100"),
                ("Ngoại ngữ", "400"),
                ("Giáo dục", "370"),
                ("Y học", "610"),
                ("Kỹ năng sống", "158.1"),
                ("Nghệ thuật", "700"),
                ("Du lịch", "910.2"),
                ("Tôn giáo", "200"),
                ("Chính trị", "320"),
                ("Luật", "340"),
                ("Kỹ thuật", "620"),
                ("Thể thao", "796")
            };

            var categories = categorySeeds.Select(c => new Category
            {
                Name = c.Name,
                DDCCode = c.DDCCode,
                CreatedAt = now,
                UpdatedAt = now
            }).ToList();

            context.Categories.AddRange(categories);
            context.SaveChanges();

            var categoryByName = context.Categories
                .ToDictionary(c => c.Name, c => c.Id);

            // =========================================================
            // 2. SEED BOOK - 25 ĐẦU SÁCH
            // =========================================================

            var bookSeeds = new (string Title, string Author,
                string ISBN, string Category, string DDC)[]
            {
                ("Nhập Môn Khoa Học Máy Tính", "Nguyễn Minh An",
                    "978-604-9000001", "Công nghệ thông tin", "004.01"),

                ("Kiến Trúc Máy Tính Căn Bản", "Trần Quốc Bảo",
                    "978-604-9000002", "Công nghệ thông tin", "004.22"),

                ("Mạng Máy Tính Và Internet", "Lê Hoàng Nam",
                    "978-604-9000003", "Công nghệ thông tin", "004.6"),

                ("Hệ Điều Hành Thực Hành", "Phạm Gia Huy",
                    "978-604-9000004", "Công nghệ thông tin", "004.3"),

                ("Ứng Dụng Máy Tính Trong Đời Sống", "Võ Thu Hà",
                    "978-604-9000005", "Công nghệ thông tin", "004.16"),

                ("Mùa Gió Qua Thành Phố", "Nguyễn An Nhiên",
                    "978-604-9000006", "Văn học", "895.9223"),

                ("Dòng Sông Và Những Ngày Xa", "Trần Minh Khuê",
                    "978-604-9000007", "Văn học", "895.92234"),

                ("Khoảng Trời Sau Ô Cửa", "Lê Phương Thảo",
                    "978-604-9000008", "Văn học", "895.9223"),

                ("Chuyện Nhỏ Ở Miền Trung", "Phạm Đức Thành",
                    "978-604-9000009", "Văn học", "895.9223"),

                ("Người Giữ Vườn Mùa Hạ", "Đỗ Thanh Lam",
                    "978-604-9000010", "Văn học", "895.9223"),

                ("Khám Phá Thế Giới Cùng Bé", "Nguyễn Mai Chi",
                    "978-604-9000011", "Thiếu nhi", "028.5"),

                ("Những Câu Chuyện Trước Giờ Ngủ", "Phạm Hồng Nhung",
                    "978-604-9000012", "Thiếu nhi", "028.5"),

                ("Tâm Lý Học Trong Giao Tiếp", "Lê Hoàng Phúc",
                    "978-604-9000013", "Tâm lý học", "153.6"),

                ("Kinh Tế Học Cho Người Mới Bắt Đầu", "Trần Hải Yến",
                    "978-604-9000014", "Kinh tế", "330.1"),

                ("Tài Chính Cá Nhân Căn Bản", "Nguyễn Quốc Khánh",
                    "978-604-9000015", "Kinh tế", "332.024"),

                ("Vật Lý Quanh Ta", "Phạm Tuấn Kiệt",
                    "978-604-9000016", "Khoa học", "530.1"),

                ("Sinh Học Và Môi Trường", "Võ Ngọc Ánh",
                    "978-604-9000017", "Khoa học", "570.1"),

                ("Dấu Tích Các Triều Đại Việt Nam", "Đặng Minh Tâm",
                    "978-604-9000018", "Lịch sử", "959.7"),

                ("Lược Khảo Lịch Sử Thế Giới", "Bùi Thanh Tùng",
                    "978-604-9000019", "Lịch sử", "909"),

                ("Địa Lý Việt Nam Qua Bản Đồ", "Nguyễn Thùy Dương",
                    "978-604-9000020", "Địa lý", "915.97"),

                ("Giáo Dục Và Phát Triển Người Học", "Lê Thị Minh",
                    "978-604-9000021", "Giáo dục", "370.1"),

                ("Chăm Sóc Sức Khỏe Gia Đình", "Trần Đức Long",
                    "978-604-9000022", "Y học", "613.04"),

                ("Rèn Luyện Thói Quen Tích Cực", "Phạm Ngọc Lan",
                    "978-604-9000023", "Kỹ năng sống", "158.1"),

                ("Nghệ Thuật Trang Trí Không Gian", "Đỗ Quỳnh Mai",
                    "978-604-9000024", "Nghệ thuật", "747"),

                ("Hành Trình Khám Phá Miền Bắc", "Vũ Thành Đạt",
                    "978-604-9000025", "Du lịch", "910.2")
            };

            var books = new List<Book>();

            foreach (var seed in bookSeeds)
            {
                int index = books.Count;
                int totalCopies = 3 + (index % 6);

                books.Add(new Book
                {
                    Isbn = seed.ISBN,
                    Title = seed.Title,
                    Author = seed.Author,
                    Publisher = index % 2 == 0
                        ? "NXB Giáo Dục"
                        : "NXB Tổng Hợp",
                    PublishYear = 2000 + (index % 24),
                    CategoryId = categoryByName[seed.Category],
                    TotalCopies = totalCopies,
                    AvailableCopies = totalCopies,
                    Description = $"Thông tin mô tả cho cuốn sách {seed.Title}.",
                    CoverImagePath = null,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            context.Books.AddRange(books);
            context.SaveChanges();

            // =========================================================
            // 3. SEED BOOKCOPY - TẠO TỪNG CUỐN SÁCH VẬT LÝ
            // =========================================================

            var bookCopySeeds = new List<BookCopy>();

            var savedBooks = context.Books
                .OrderBy(b => b.Id)
                .ToList();

            for (int i = 0; i < savedBooks.Count; i++)
            {
                var book = savedBooks[i];
                var seed = bookSeeds[i];

                int totalCopies = book.TotalCopies ?? 0;

                // Ký hiệu xếp giá dạng đơn giản:
                // Số DDC chi tiết + ký hiệu tác giả + chữ đầu nhan đề.
                string authorCode = GenerateCutterCode(book.Author);

                string titleInitial = !string.IsNullOrWhiteSpace(book.Title)
                    ? book.Title.Trim().Substring(0, 1).ToLowerInvariant()
                    : "x";

                string callNumber =
                    $"{seed.DDC} {authorCode}{titleInitial}";

                for (int copyIndex = 1; copyIndex <= totalCopies; copyIndex++)
                {
                    bookCopySeeds.Add(new BookCopy
                    {
                        CopyId =
                            $"LIB-{book.Id:D4}-{copyIndex:D2}",

                        BookId = book.Id,

                        ShelfCode = "CHUA-XEP-KE",

                        CallNumber = callNumber,

                        Status = BookCopyStatus.AVAILABLE,

                        CreatedAt = now
                    });
                }
            }

            context.BookCopies.AddRange(bookCopySeeds);
            context.SaveChanges();

            // Lấy bản sao theo ID để gán phiếu mượn.
            var bookCopyList = context.BookCopies
                .OrderBy(bc => bc.Id)
                .ToList();

            // =========================================================
            // 4. SEED MEMBER - 30 ĐỘC GIẢ
            // =========================================================

            var memberSeeds = new[]
            {
                ("Nguyễn Minh Anh", "minhanh@example.com", "0910000001", "12 Lê Lợi, Hà Nội"),
                ("Trần Quốc Bảo", "quocbao@example.com", "0910000002", "24 Nguyễn Huệ, Đà Nẵng"),
                ("Lê Hoàng Nam", "hoangnam@example.com", "0910000003", "36 Trần Phú, Hải Phòng"),
                ("Phạm Gia Huy", "giahuy@example.com", "0910000004", "48 Hùng Vương, Huế"),
                ("Võ Thu Hà", "thuha@example.com", "0910000005", "50 Hai Bà Trưng, Hà Nội"),
                ("Đặng Minh Tâm", "minhtam@example.com", "0910000006", "62 Điện Biên Phủ, TP. Hồ Chí Minh"),
                ("Bùi Thanh Tùng", "thanhtung@example.com", "0910000007", "74 Phan Chu Trinh, Hội An"),
                ("Nguyễn Thùy Dương", "thuyduong@example.com", "0910000008", "86 Bạch Đằng, Đà Nẵng"),
                ("Lê Thị Minh", "thiminh@example.com", "0910000009", "98 Cầu Giấy, Hà Nội"),
                ("Trần Đức Long", "duclong@example.com", "0910000010", "10 Nguyễn Văn Linh, Cần Thơ"),
                ("Phạm Ngọc Lan", "ngoclan@example.com", "0910000011", "22 Võ Thị Sáu, Vũng Tàu"),
                ("Đỗ Quỳnh Mai", "quynhmai@example.com", "0910000012", "34 Lý Thường Kiệt, Hà Nội"),
                ("Vũ Thành Đạt", "thanhdat@example.com", "0910000013", "46 Nguyễn Trãi, Thanh Hóa"),
                ("Nguyễn An Nhiên", "annhien@example.com", "0910000014", "58 Trần Hưng Đạo, Đà Lạt"),
                ("Trần Minh Khuê", "minhkhue@example.com", "0910000015", "60 Lê Duẩn, Quảng Trị"),
                ("Lê Phương Thảo", "phuongthao@example.com", "0910000016", "72 Nguyễn Du, Hà Tĩnh"),
                ("Phạm Đức Thành", "ducthanh@example.com", "0910000017", "84 Hoàng Diệu, Đà Nẵng"),
                ("Đỗ Thanh Lam", "thanhlam@example.com", "0910000018", "96 Trường Chinh, Hà Nội"),
                ("Nguyễn Mai Chi", "maichi@example.com", "0910000019", "18 Nguyễn Đình Chiểu, TP. Hồ Chí Minh"),
                ("Phạm Hồng Nhung", "hongnhung@example.com", "0910000020", "20 Lạch Tray, Hải Phòng"),
                ("Lê Hoàng Phúc", "hoangphuc@example.com", "0910000021", "32 Phan Đình Phùng, Hà Nội"),
                ("Trần Hải Yến", "haiyen@example.com", "0910000022", "44 Nguyễn Chí Thanh, Huế"),
                ("Nguyễn Quốc Khánh", "quockhanh@example.com", "0910000023", "56 Võ Nguyên Giáp, Đà Nẵng"),
                ("Phạm Tuấn Kiệt", "tuankiet@example.com", "0910000024", "68 Lê Hồng Phong, Nha Trang"),
                ("Võ Ngọc Ánh", "ngocanh@example.com", "0910000025", "70 Nguyễn Văn Cừ, Cần Thơ"),
                ("Nguyễn Hải Đăng", "haidang@example.com", "0910000026", "82 Phạm Văn Đồng, Hà Nội"),
                ("Trần Bảo Ngọc", "baongoc@example.com", "0910000027", "94 Nguyễn Thị Minh Khai, Đà Nẵng"),
                ("Lê Nhật Minh", "nhatminh@example.com", "0910000028", "16 Cách Mạng Tháng Tám, TP. Hồ Chí Minh"),
                ("Phạm Khánh Linh", "khanhlinh@example.com", "0910000029", "28 Lý Tự Trọng, Đà Lạt"),
                ("Đỗ Hoài Phương", "hoaiphuong@example.com", "0910000030", "40 Trần Bình Trọng, Hà Nội")
            };

            var members = memberSeeds.Select((seed, index) =>
            {
                int memberNumber = index + 1;
                bool expired = memberNumber % 6 == 0;

                return new Member
                {
                    MemberCode = $"MB{memberNumber:D4}",
                    FullName = seed.Item1,
                    Email = seed.Item2,
                    Phone = seed.Item3,
                    Address = seed.Item4,
                    JoinDate = now.AddMonths(-(memberNumber % 12)),
                    ExpiryDate = expired
                        ? now.AddDays(-memberNumber)
                        : now.AddMonths(3 + (memberNumber % 6)),
                    Status = expired
                        ? MemberStatus.EXPIRED
                        : MemberStatus.ACTIVE,
                    LostBookCount = memberNumber is >= 24 and <= 26 ? 1 : 0,
                    CreatedAt = now,
                    UpdatedAt = now
                };
            }).ToList();

            context.Members.AddRange(members);
            context.SaveChanges();

            var memberList = context.Members
                .OrderBy(m => m.Id)
                .ToList();

            // =========================================================
            // 5. SEED BORROW RECORD - 30 PHIẾU MƯỢN
            // =========================================================

            var records = new List<BorrowRecord>();

            for (int i = 0; i < 30; i++)
            {
                DateTime borrowDate;
                DateTime dueDate;
                DateTime? returnDate = null;
                string? note = null;
                BookStatus status;

                if (i < 8)
                {
                    status = BookStatus.OVERDUE;
                    dueDate = now.Date.AddDays(-(i + 2));
                    borrowDate = dueDate.AddDays(-14);
                    note = "Đang chờ độc giả trả sách quá hạn";
                }
                else if (i < 16)
                {
                    status = BookStatus.BORROWING;
                    borrowDate = now.AddDays(-(i + 3));
                    dueDate = now.Date.AddDays(7 + (i % 5));
                }
                else if (i < 23)
                {
                    status = BookStatus.RETURNED;
                    borrowDate = now.AddDays(-(30 + i));
                    dueDate = borrowDate.AddDays(14);
                    returnDate = dueDate.AddDays(i % 3);
                }
                else if (i < 26)
                {
                    status = BookStatus.LOST;
                    borrowDate = now.AddDays(-35);
                    dueDate = now.AddDays(-21);
                    note = "Độc giả đã báo mất sách";
                }
                else
                {
                    status = BookStatus.CANCELLED;
                    borrowDate = now.AddDays(-2);
                    dueDate = now.AddDays(12);
                    note = "Phiếu mượn được hủy theo yêu cầu";
                }

                var copy = bookCopyList[i];

                records.Add(new BorrowRecord
                {
                    BorrowCode = $"BR-{now.Year}-{i + 1:D4}",
                    MemberId = memberList[i].Id,
                    BookCopyId = copy.Id,
                    BorrowDate = borrowDate,
                    DueDate = dueDate,
                    ReturnDate = returnDate,
                    Status = status,
                    Note = note,
                    CreatedAt = now,
                    UpdatedAt = now
                });

                if (status == BookStatus.BORROWING ||
                    status == BookStatus.OVERDUE)
                {
                    copy.Status = BookCopyStatus.BORROWING;
                }
                else if (status == BookStatus.LOST)
                {
                    copy.Status = BookCopyStatus.LOST;
                }
            }

            context.BorrowRecords.AddRange(records);
            context.SaveChanges();

            // =========================================================
            // 6. ĐỒNG BỘ TOTALCOPIES VÀ AVAILABLECOPIES
            // =========================================================

            var allBooks = context.Books
                .Include(b => b.BookCopies)
                .ToList();

            foreach (var book in allBooks)
            {
                book.TotalCopies = book.BookCopies.Count;

                book.AvailableCopies = book.BookCopies.Count(
                    bc => bc.Status == BookCopyStatus.AVAILABLE);

                book.UpdatedAt = now;
            }

            context.SaveChanges();

            // =========================================================
            // 7. SEED FINE - TIỀN PHẠT QUÁ HẠN
            // =========================================================

            const decimal finePerDay = 5000m;
            DateTime today = now.Date;

            var overdueRecords = context.BorrowRecords
                .Where(r => r.Status == BookStatus.OVERDUE)
                .OrderBy(r => r.Id)
                .ToList();

            var fines = new List<Fine>();

            foreach (var record in overdueRecords)
            {
                int overdueDays = Math.Max(
                    0,
                    (today - record.DueDate.Date).Days
                );

                decimal amount = overdueDays * finePerDay;

                bool isPaid = record.Id % 3 == 0;

                fines.Add(new Fine
                {
                    BorrowRecordId = record.Id,
                    Amount = amount,
                    Reason = $"Trả sách trễ hạn {overdueDays} ngày",
                    IsPaid = isPaid,
                    PaidDate = isPaid ? now.AddDays(-1) : null,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }

            context.Fines.AddRange(fines);
            context.SaveChanges();

            // =========================================================
            // 8. SEED FINE PER DAY - MỨC PHẠT MẶC ĐỊNH
            // =========================================================

            context.FinePerDays.Add(new FinePerDay
            {
                Price = finePerDay,
                UpdatedAt = now
            });
            context.SaveChanges();

            // =========================================================
            // 9. SEED USER - GIỮ NGUYÊN 2 TÀI KHOẢN MẪU
            // =========================================================

            var users = new List<User>
            {
                new User
                {
                    Username = "admin",
                    PasswordHash =
                        BCrypt.Net.BCrypt.HashPassword("123456aa"),
                    FullName = "Admin",
                    Email = "admin@gmail.com",
                    Role = UseRole.ADMIN,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                },

                new User
                {
                    Username = "library",
                    PasswordHash =
                        BCrypt.Net.BCrypt.HashPassword("123456aa"),
                    FullName = "Library",
                    Email = "library@gmail.com",
                    Role = UseRole.LIBRARIAN,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                }
            };

            context.Users.AddRange(users);
            context.SaveChanges();
        }

        // =============================================================
        // CUTTER CODE MINIMAL - PHỤC VỤ DỮ LIỆU DEMO
        // Lưu ý: Đây không phải thuật toán Cutter chính thức.
        // =============================================================

        private static string GenerateCutterCode(string? author)
        {
            if (string.IsNullOrWhiteSpace(author))
            {
                return "X";
            }

            string normalized = author.Trim();

            string[] parts = normalized.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries);

            string surname = parts[^1];

            return surname.Substring(0, 1).ToUpperInvariant();
        }
    }
}