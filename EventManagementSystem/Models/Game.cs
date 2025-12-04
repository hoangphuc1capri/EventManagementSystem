using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Game
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = string.Empty; // VD: Kéo co, Nhảy bao bố
        public string? Rules { get; set; } // Luật chơi
        public int MaxPoints { get; set; } = 100; // Điểm tối đa

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        public ICollection<GameScore> Scores { get; set; } = new List<GameScore>();
    }
}