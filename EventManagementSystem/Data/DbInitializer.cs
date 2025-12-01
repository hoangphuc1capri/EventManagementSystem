using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // --- KIỂM TRA: CHỈ SEED KHI DATABASE TRỐNG ---
            if (context.Users.Any()) return;

            // ==========================================
            // 1. TẠO ROLES
            // ==========================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
            await context.SaveChangesAsync();

            // ==========================================
            // 2. TẠO TÀI KHOẢN MẪU
            // ==========================================
            var users = new Dictionary<string, AppUser>();

            users["admin"] = new AppUser { UserName = "admin@ems.com", Email = "admin@ems.com", FullName = "Adminstrator", EmailConfirmed = true };
            users["manager"] = new AppUser { UserName = "manager@ems.com", Email = "manager@ems.com", FullName = "Quản Lý A (An)", EmailConfirmed = true };
            users["staff1"] = new AppUser { UserName = "staff1@ems.com", Email = "staff1@ems.com", FullName = "Nhân Viên Ba", EmailConfirmed = true };
            users["staff2"] = new AppUser { UserName = "staff2@ems.com", Email = "staff2@ems.com", FullName = "Nhân Viên Cúc", EmailConfirmed = true };
            users["user1"] = new AppUser { UserName = "user1@ems.com", Email = "user1@ems.com", FullName = "Khách Hàng Dũng", EmailConfirmed = true };
            users["user2"] = new AppUser { UserName = "user2@ems.com", Email = "user2@ems.com", FullName = "Khách Hàng Lan", EmailConfirmed = true };

            await userManager.CreateAsync(users["admin"], "Password@123"); await userManager.AddToRoleAsync(users["admin"], "Admin");
            await userManager.CreateAsync(users["manager"], "Password@123"); await userManager.AddToRoleAsync(users["manager"], "EventManager");
            await userManager.CreateAsync(users["staff1"], "Password@123"); await userManager.AddToRoleAsync(users["staff1"], "Staff");
            await userManager.CreateAsync(users["staff2"], "Password@123"); await userManager.AddToRoleAsync(users["staff2"], "Staff");
            await userManager.CreateAsync(users["user1"], "Password@123"); await userManager.AddToRoleAsync(users["user1"], "User");
            await userManager.CreateAsync(users["user2"], "Password@123"); await userManager.AddToRoleAsync(users["user2"], "User");

            await context.SaveChangesAsync();

            // ==========================================
            // 3. TẠO DỮ LIỆU CHUNG (ROOMS & EQUIPMENTS)
            // ==========================================
            var rooms = new List<Room>
            {
                new Room { Name = "Hội trường A1", Capacity = 200, Location = "Tòa A" },
                new Room { Name = "Phòng họp B201", Capacity = 20, Location = "Tòa B" },
                new Room { Name = "Sảnh sự kiện C", Capacity = 500, Location = "Tòa C" },
                new Room { Name = "Phòng Studio D3", Capacity = 10, Location = "Tòa D" }
            };
            context.Rooms.AddRange(rooms);

            var equipments = new List<Equipment>
            {
                new Equipment { Name = "Micro không dây", Quantity = 20 },
                new Equipment { Name = "Máy chiếu Full HD", Quantity = 5 },
                new Equipment { Name = "Loa di động", Quantity = 10 },
                new Equipment { Name = "Laptop Dell XPS", Quantity = 8 },
                new Equipment { Name = "Standee quảng cáo", Quantity = 50 },
                new Equipment { Name = "Bảng trắng Flipchart", Quantity = 15 }
            };
            context.Equipments.AddRange(equipments);
            await context.SaveChangesAsync();

            // ==========================================
            // 4. TẠO SỰ KIỆN MẪU
            // ==========================================
            var events = new List<Event>
            {
                // 1. Sự kiện Sắp diễn ra
                new Event { Name = "Workshop Marketing 2025", Description = "Chiến lược Marketing đột phá cho kỷ nguyên số.", ImageUrl = "https://images.unsplash.com/photo-1542744173-8e7e53415bb0", StartDate = DateTime.Now.AddDays(7), EndDate = DateTime.Now.AddDays(7).AddHours(4), IsActive = true, RoomId = rooms[0].Id, CreatorId = users["manager"].Id, EstimatedBudget = 20000000 },
                // 2. Sự kiện Đang diễn ra
                new Event { Name = "Ngày hội Việc làm IT", Description = "Cơ hội phỏng vấn trực tiếp với các công ty công nghệ hàng đầu.", ImageUrl = "https://images.unsplash.com/photo-1521737711867-e3b97375f902", StartDate = DateTime.Now.AddHours(-2), EndDate = DateTime.Now.AddHours(6), IsActive = true, RoomId = rooms[2].Id, CreatorId = users["manager"].Id, EstimatedBudget = 15000000 },
                // 3. Sự kiện Đã kết thúc
                new Event { Name = "Khóa học Thiết kế Cơ bản", Description = "Khóa học 1 ngày về các nguyên lý thiết kế cho người mới bắt đầu.", ImageUrl = "https://images.unsplash.com/photo-1558655146-d09347e92766", StartDate = DateTime.Now.AddDays(-30), EndDate = DateTime.Now.AddDays(-30).AddHours(8), IsActive = true, RoomId = rooms[1].Id, CreatorId = users["manager"].Id, EstimatedBudget = 5000000 },
                // 4. Sự kiện Bị hủy
                new Event { Name = "Team Building Mùa Hè", Description = "Hoạt động ngoài trời (đã bị hủy do thời tiết).", ImageUrl = "https://images.unsplash.com/photo-1531338622191-170a48037b37", StartDate = DateTime.Now.AddDays(15), EndDate = DateTime.Now.AddDays(15).AddHours(8), IsActive = false, RoomId = rooms[2].Id, CreatorId = users["manager"].Id, EstimatedBudget = 30000000 }
            };
            context.Events.AddRange(events);
            await context.SaveChangesAsync();

            // ==========================================
            // 5. TẠO DỮ LIỆU LIÊN KẾT CHI TIẾT
            // ==========================================
            var marketingEvent = events[0];
            var itJobFairEvent = events[1];
            var designCourseEvent = events[2];

            // --- Dữ liệu cho Workshop Marketing (Sắp diễn ra) ---
            context.StaffAssignments.AddRange(new StaffAssignment { EventId = marketingEvent.Id, StaffId = users["staff1"].Id });
            context.Tasks.AddRange(
                new TaskItem { Title = "In standee quảng cáo", Deadline = marketingEvent.StartDate.AddDays(-3), AssigneeId = users["staff1"].Id, EventId = marketingEvent.Id, Phase = "PreEvent", Status = "InProgress" },
                new TaskItem { Title = "Chuẩn bị teabreak", Deadline = marketingEvent.StartDate.AddHours(-1), AssigneeId = users["staff1"].Id, EventId = marketingEvent.Id, Phase = "PreEvent", Status = "Pending" }
            );
            context.Budgets.AddRange(
                new Budget { ItemName = "Thuê diễn giả", EstimatedCost = 10000000, EventId = marketingEvent.Id },
                new Budget { ItemName = "Teabreak", EstimatedCost = 5000000, EventId = marketingEvent.Id }
            );
            context.Registrations.AddRange(
                new Registration { EventId = marketingEvent.Id, UserId = users["user1"].Id, Status = "Pending" },
                new Registration { EventId = marketingEvent.Id, UserId = users["user2"].Id, Status = "Pending" }
            );

            // --- Dữ liệu cho Ngày hội Việc làm (Đang diễn ra) ---
            context.StaffAssignments.AddRange(
                new StaffAssignment { EventId = itJobFairEvent.Id, StaffId = users["staff1"].Id },
                new StaffAssignment { EventId = itJobFairEvent.Id, StaffId = users["staff2"].Id }
            );
            context.Tasks.AddRange(
                new TaskItem { Title = "Hỗ trợ check-in sảnh chính", Deadline = itJobFairEvent.StartDate.AddHours(1), AssigneeId = users["staff1"].Id, EventId = itJobFairEvent.Id, Phase = "DuringEvent", Status = "InProgress" },
                new TaskItem { Title = "Điều phối khu vực phỏng vấn", Deadline = itJobFairEvent.StartDate.AddHours(2), AssigneeId = users["staff2"].Id, EventId = itJobFairEvent.Id, Phase = "DuringEvent", Status = "Pending" }
            );
            // Chấm công cho Staff 1
            context.StaffAttendances.Add(new StaffAttendance { EventId = itJobFairEvent.Id, StaffId = users["staff1"].Id, CheckInTime = DateTime.Now.AddMinutes(-30) });
            // Báo cáo sự cố
            context.Incidents.Add(new Incident { Title = "Hỏng micro ở sân khấu phụ", Description = "Micro số 2 bị rè, cần thay thế gấp.", Severity = "Medium", EventId = itJobFairEvent.Id, ReportedByUserId = users["staff2"].Id });

            // --- Dữ liệu cho Khóa học Thiết kế (Đã kết thúc) ---
            context.Tasks.Add(new TaskItem { Title = "Gửi email cảm ơn và feedback form", Deadline = designCourseEvent.EndDate.AddDays(1), AssigneeId = users["manager"].Id, EventId = designCourseEvent.Id, Phase = "PostEvent", Status = "Done", ReportContent = "Đã gửi email cho 18/20 người tham dự." });
            context.Budgets.Add(new Budget { ItemName = "Thuê phòng", EstimatedCost = 3000000, ActualCost = 3000000, EventId = designCourseEvent.Id });
            // User đã tham gia và feedback
            context.Registrations.Add(new Registration { EventId = designCourseEvent.Id, UserId = users["user1"].Id, Status = "CheckedIn" });
            context.Feedbacks.Add(new Feedback { EventId = designCourseEvent.Id, UserId = users["user1"].Id, OverallRating = 5, ContentRating = 5, TimeRating = 4, OrganizationRating = 5, Comment = "Nội dung rất hay và bổ ích!" });
            context.Registrations.Add(new Registration { EventId = designCourseEvent.Id, UserId = users["user2"].Id, Status = "CheckedIn" });
            context.Feedbacks.Add(new Feedback { EventId = designCourseEvent.Id, UserId = users["user2"].Id, OverallRating = 4, ContentRating = 4, TimeRating = 3, OrganizationRating = 4, Comment = "Thời gian thực hành hơi ít." });

            await context.SaveChangesAsync();
        }
    }
}