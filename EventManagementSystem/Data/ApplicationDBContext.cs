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
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Có thể cấu hình thêm fluent API ở đây nếu cần
        }
    }
}