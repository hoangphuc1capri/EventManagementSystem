using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = null!; // Cam kết không null

        [Required]
        public string Location { get; set; } = null!;

        public int Capacity { get; set; }
        public string? Description { get; set; } // Thêm dấu ? nghĩa là cho phép null

        // Khởi tạo List rỗng ngay từ đầu
        public ICollection<Event> Events { get; set; } = new List<Event>();
    }
}