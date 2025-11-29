using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    public class Equipment
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = null!; // Ví dụ: Micro không dây

        public string? ImageUrl { get; set; }

        public int Quantity { get; set; } // Tổng số lượng trong kho

        public string? Description { get; set; }
    }
}