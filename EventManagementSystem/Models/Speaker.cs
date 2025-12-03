using System.ComponentModel.DataAnnotations;

namespace EventManagementSystem.Models
{
    public class Speaker
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? JobTitle { get; set; } // Ví dụ: CEO, Senior Dev
        public string? Company { get; set; }
        public string? Bio { get; set; } // Giới thiệu ngắn
        public string? ImageUrl { get; set; }
        public string? Email { get; set; }
    }
}