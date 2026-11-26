using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Models
{
    [Index(nameof(CopyId), IsUnique = true)]
    public class BookCopy
    {
        public BookCopy()
        {
            BorrowRecords = new HashSet<BorrowRecord>();
        }
        [Key]
        public int Id { get; set; }

        [Required]
        [Display(Name = "Mã vạch / ID cuốn sách")]
        public string CopyId { get; set; }

        [Required]
        public int BookId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập vị trí kệ")]
        [Display(Name = "Vị trí kệ")]
        public string ShelfCode { get; set; }

        [Display(Name = "Ký hiệu xếp giá")]
        public string CallNumber { get; set; }

        [Display(Name = "Trạng thái")]
        public BookCopyStatus Status { get; set; } = BookCopyStatus.AVAILABLE;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        [ForeignKey("BookId")]
        public virtual Book? Book { get; set; }
        public virtual ICollection<BorrowRecord> BorrowRecords { get; set; }
    }
    public enum BookCopyStatus
    {
        AVAILABLE,
        BORROWING,
        LOST
    }
}