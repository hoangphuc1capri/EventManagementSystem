using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventManagementSystem.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = null!; // Fix lỗi vàng

        public string? Description { get; set; }
        public string? ImageUrl { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; } = true;

        public int RoomId { get; set; }
        [ForeignKey("RoomId")]
        public Room? Room { get; set; } // Thêm ? để tránh lỗi khi chưa load data

        public string? CreatorId { get; set; }
        [ForeignKey("CreatorId")]
        public AppUser? Creator { get; set; } // Thêm ?

        [Column(TypeName = "decimal(18, 2)")]
        public decimal EstimatedBudget { get; set; } // Ngân sách dự kiến tổng
        public EventType Type { get; set; } = EventType.Workshop;
        public string? SafetyRules { get; set; } // VD: "Vui lòng mặc quần dài, mang giày kín mũi..."

        [Column(TypeName = "decimal(18, 2)")]
        public decimal GrantAmount { get; set; } = 0;

        [Column(TypeName = "decimal(18, 2)")]
        public decimal TicketPrice { get; set; } = 0;

        // --- Các Collection mới ---
        public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
        public ICollection<Budget> Budgets { get; set; } = new List<Budget>();

        public ICollection<Registration> Registrations { get; set; } = new List<Registration>();
        public ICollection<EventEquipment> EventEquipments { get; set; } = new List<EventEquipment>();
        // Trong class Event
        public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
        public ICollection<StaffAssignment> StaffAssignments { get; set; } = new List<StaffAssignment>();
        public ICollection<Incident> Incidents { get; set; } = new List<Incident>();
        public ICollection<EventFile> EventFiles { get; set; } = new List<EventFile>();
        public ICollection<EventSession> Sessions { get; set; } = new List<EventSession>();
        public ICollection<Booth> Booths { get; set; } = new List<Booth>();
        public ICollection<Team> Teams { get; set; } = new List<Team>();
        public ICollection<Match> Matches { get; set; } = new List<Match>();
        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
        public ICollection<Game> Games { get; set; } = new List<Game>();
        public ICollection<Sponsor> Sponsors { get; set; } = new List<Sponsor>();
        public ICollection<ExpenseSpeaker> ExpenseSpeakers { get; set; } = new List<ExpenseSpeaker>();
        public ICollection<ExpenseAward> ExpenseAwards { get; set; } = new List<ExpenseAward>();
        public ICollection<ExpenseLogistic> ExpenseLogistics { get; set; } = new List<ExpenseLogistic>();
        public ICollection<ExpenseSetup> ExpenseSetups { get; set; } = new List<ExpenseSetup>();
        public ICollection<PaymentRequest> PaymentRequests { get; set; } = new List<PaymentRequest>();
        public ICollection<TicketType> TicketTypes { get; set; } = new List<TicketType>();

    }
}