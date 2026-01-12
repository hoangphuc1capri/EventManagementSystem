using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace EventManagementSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Room> Rooms { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }

        public DbSet<Equipment> Equipments { get; set; }
        public DbSet<EventEquipment> EventEquipments { get; set; }

        public DbSet<Feedback> Feedbacks { get; set; }

        public DbSet<StaffAssignment> StaffAssignments { get; set; }

        public DbSet<Incident> Incidents { get; set; }

        public DbSet<TaskItem> Tasks { get; set; }
        public DbSet<Budget> Budgets { get; set; }

        public DbSet<StaffAttendance> StaffAttendances { get; set; }
        public DbSet<EventFile> EventFiles { get; set; }
        public DbSet<TaskAssignment> TaskAssignments { get; set; }
        public DbSet<Speaker> Speakers { get; set; }
        public DbSet<EventSession> EventSessions { get; set; }
        public DbSet<Exhibitor> Exhibitors { get; set; }
        public DbSet<Booth> Booths { get; set; }
        public DbSet<Team> Teams { get; set; }
        public DbSet<Match> Matches { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Game> Games { get; set; }
        public DbSet<GameScore> GameScores { get; set; }
        public DbSet<Sponsor> Sponsors { get; set; }
        public DbSet<ExpenseSpeaker> ExpenseSpeakers { get; set; }
        public DbSet<ExpenseAward> ExpenseAwards { get; set; }
        public DbSet<ExpenseLogistic> ExpenseLogistics { get; set; }
        public DbSet<ExpenseSetup> ExpenseSetups { get; set; }
        public DbSet<PaymentRequest> PaymentRequests { get; set; }
        public DbSet<MaintenanceLog> MaintenanceLogs { get; set; }
        public DbSet<EquipmentUnit> EquipmentUnits { get; set; }
        public DbSet<TicketType> TicketTypes { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Section> Sections { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<GameScore>()
                    .HasOne(s => s.Team)
                    .WithMany()
                    .HasForeignKey(s => s.TeamId)
                    .OnDelete(DeleteBehavior.Restrict); // Hoặc DeleteBehavior.NoAction

            // (Tùy chọn) Khi xóa Game, vẫn cho phép xóa Score (Cascade) bình thường
            builder.Entity<GameScore>()
                .HasOne(s => s.Game)
                .WithMany(g => g.Scores)
                .HasForeignKey(s => s.GameId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}