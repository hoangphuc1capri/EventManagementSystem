using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Match
    {
        public int Id { get; set; }
        public string RoundName { get; set; } = "Vòng bảng"; // Vòng loại, Bán kết, Chung kết...
        public DateTime StartTime { get; set; }

        public int EventId { get; set; }
        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        // Đội A
        public int? TeamAId { get; set; }
        [ForeignKey("TeamAId")]
        public Team? TeamA { get; set; }
        public int ScoreA { get; set; } = 0;

        // Đội B
        public int? TeamBId { get; set; }
        [ForeignKey("TeamBId")]
        public Team? TeamB { get; set; }
        public int ScoreB { get; set; } = 0;

        public string Status { get; set; } = "Scheduled"; // Scheduled, Live, Finished
    }
}
