using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Models
{
    public class BorrowRecord
    {
        [Key]
        public int Id { get; set; }
        public string BorrowCode { get; set; }
        public int MemberId { get; set; }
        public int BookCopyId { get; set; }
        public DateTime BorrowDate { get; set; } = DateTime.Now;
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public BookStatus Status { get; set; } = BookStatus.BORROWING;
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        [ForeignKey("MemberId")]
        public virtual Member? Member { get; set; }
        [ForeignKey("BookCopyId")]
        public virtual BookCopy? BookCopy { get; set; }

    }
    public enum BookStatus
    {
        BORROWING,
        RETURNED,
        OVERDUE,
        LOST,
        CANCELLED
    }
}
