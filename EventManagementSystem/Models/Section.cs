using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic; // Để dùng ICollection

namespace EventManagementSystem.Models
{
    // Định nghĩa Enum loại khu vực
    public enum SectionType
    {
        Seated = 0,    // Ghế ngồi (Có vé)
        Standing = 1,  // Đứng (Có vé)
        Visual = 2     // Sân khấu, Màn hình, Cổng... (Không bán vé, chỉ hiển thị)
    }

    public class Section
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty; // VD: Khán đài A

        public SectionType Type { get; set; } = SectionType.Seated;

        public int RowCount { get; set; } = 0;
        public int ColCount { get; set; } = 0;
        public int Capacity { get; set; } = 0;

        [Column(TypeName = "decimal(18, 2)")]
        public decimal BasePrice { get; set; } = 0; // Giá vé cơ bản

        public int RoomId { get; set; }
        [ForeignKey("RoomId")]
        public Room? Room { get; set; }
        // Tọa độ hiển thị trên bản đồ (Canvas)
        public int X { get; set; } = 0; // Left
        public int Y { get; set; } = 0; // Top
        public int Width { get; set; } = 150; // Chiều rộng hiển thị
        public int Height { get; set; } = 100; // Chiều cao hiển thị

        // Màu sắc đại diện (để phân biệt khu A, khu B)
        public string ColorCode { get; set; } = "#4f46e5";
        public ICollection<Seat> Seats { get; set; } = new List<Seat>();
    }
}