using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class TaskAssignment
    {
        public int Id { get; set; }

        public int TaskId { get; set; }
        [ForeignKey("TaskId")]
        public TaskItem? Task { get; set; }

        public string StaffId { get; set; } = string.Empty;
        [ForeignKey("StaffId")]
        public AppUser? Staff { get; set; }
    }
}