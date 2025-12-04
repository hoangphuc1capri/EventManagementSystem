namespace EventManagementSystem.Models
{
    public class TeamStanding
    {
        public Team Team { get; set; } = null!;
        public int Played { get; set; } = 0;
        public int Won { get; set; } = 0;
        public int Drawn { get; set; } = 0;
        public int Lost { get; set; } = 0;
        public int GoalsFor { get; set; } = 0; // Bàn thắng
        public int GoalsAgainst { get; set; } = 0; // Bàn thua

        public int GoalDifference => GoalsFor - GoalsAgainst;
        public int Points => (Won * 3) + (Drawn * 1);
    }
}