using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class GameScore
    {
        public int Id { get; set; }
        public int Score { get; set; } = 0;

        public int GameId { get; set; }
        [ForeignKey("GameId")]
        public Game? Game { get; set; }

        public int TeamId { get; set; }
        [ForeignKey("TeamId")]
        public Team? Team { get; set; }
    }
}