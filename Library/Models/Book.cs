using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Models
{
    [Index(nameof(Isbn), IsUnique = true)]
    public class Book
    {
        public Book()
        {
            BookCopies = new HashSet<BookCopy>();
        }
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã ISBN không được để trống")]
        [Display(Name = "Mã định danh")]
        public string Isbn { get; set; }

        [Required(ErrorMessage = "Tên sách không được để trống")]
        [Display(Name = "Tiêu đề")]
        public string Title { get; set; }

        [Required(ErrorMessage = "Tác giả không được để trống")]
        [Display(Name = "Tác giả")]
        public string Author { get; set; }

        [Required(ErrorMessage = "Nhà xuất bản không được để trống")]
        [Display(Name = "Nhà xuất bản")]
        public string Publisher { get; set; }

        [Required(ErrorMessage = "Năm xuất bản không được để trống")]
        public int? PublishYear { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn thể loại")]
        [Display(Name = "Danh mục")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Yêu cầu nhập tổng số sách")]
        public int? TotalCopies { get; set; }

        public int? AvailableCopies { get; set; }

        [Unicode(true)]
        public string? Description { get; set; }

        [Display(Name = "Ảnh bìa")]
        public string? CoverImagePath { get; set; }

        [NotMapped]
        public IFormFile? CoverImage { get; set; }

        public DateTime? DeletedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public virtual Category? Category { get; set; }
        public virtual ICollection<BookCopy> BookCopies { get; set; }
    }
}
