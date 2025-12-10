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

            // 1. KIỂM TRA DATABASE (Nếu có user rồi thì thôi)
            context.Database.EnsureCreated();
            if (context.Users.Any()) return;

            // ==========================================
            // 1. TẠO ROLES & ACCOUNTS
            // ==========================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var role in roleNames) await roleManager.CreateAsync(new IdentityRole(role));

            var users = new Dictionary<string, AppUser>();

            // Helper tạo user
            async Task CreateUser(string key, string name, string role)
            {
                var user = new AppUser { UserName = $"{key}@ems.com", Email = $"{key}@ems.com", FullName = name, EmailConfirmed = true };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users[key] = user;
            }

            await CreateUser("admin", "System Administrator", "Admin");
            await CreateUser("manager", "Nguyễn Quản Lý (PM)", "EventManager");
            await CreateUser("staff1", "Trần Hậu Cần (Logistics)", "Staff");
            await CreateUser("staff2", "Lê Truyền Thông (Media)", "Staff");
            await CreateUser("user1", "Phạm Khách Hàng", "User");
            await CreateUser("user2", "Vũ Vận Động Viên", "User");

            await context.SaveChangesAsync();

            // ==========================================
            // 2. MASTER DATA (PHÒNG & THIẾT BỊ)
            // ==========================================
            var room = new Room { Name = "Sân Vận Động Quốc Gia", Capacity = 5000, Location = "Khu Liên hợp Thể thao", Description = "Sân cỏ tiêu chuẩn FIFA, có khán đài VIP." };
            context.Rooms.Add(room);

            // Tạo thiết bị & Unit con
            var eqMic = new Equipment { Name = "Loa Kéo JBL", Category = EquipmentCategory.Audio, ImageUrl = "https://images.unsplash.com/photo-1545167622-3a6ac156bb0f" };
            var eqCam = new Equipment { Name = "Camera Sony 4K", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1516035069371-29a1b244cc32" };
            context.Equipments.AddRange(eqMic, eqCam);
            await context.SaveChangesAsync();

            // Sinh Unit (Asset Tagging)
            for (int i = 1; i <= 5; i++) context.EquipmentUnits.Add(new EquipmentUnit { EquipmentId = eqMic.Id, UnitCode = $"SPK-{i:000}", Status = UnitStatus.Available });
            for (int i = 1; i <= 3; i++) context.EquipmentUnits.Add(new EquipmentUnit { EquipmentId = eqCam.Id, UnitCode = $"CAM-{i:000}", Status = UnitStatus.Available });
            await context.SaveChangesAsync();


            // ==========================================
            // 3. TẠO "SIÊU SỰ KIỆN" (THE ONE EVENT)
            // ==========================================
            var superEvent = new Event
            {
                Name = "EMS Champions League 2025",
                Type = EventType.Sport, // Chọn Sport để demo nhiều tính năng nhất (Teams/Matches)
                Description = "Giải đấu thể thao lớn nhất năm dành cho khối công nghệ.\nQuy tụ 4 đội tuyển mạnh nhất tranh cúp vô địch.\nCó xe đưa đón và tiệc nhẹ sau trận đấu.",
                ImageUrl = "https://images.unsplash.com/photo-1522770179533-24471fcdba45",
                StartDate = DateTime.Now.AddDays(2),   // Diễn ra sau 2 ngày
                EndDate = DateTime.Now.AddDays(2).AddHours(5),
                RoomId = room.Id,
                CreatorId = users["manager"].Id,
                IsActive = true,
                GrantAmount = 50000000, // Quỹ 50tr
                TicketPrice = 0 // Giá mặc định (sẽ dùng TicketType để bán vé)
            };
            context.Events.Add(superEvent);
            await context.SaveChangesAsync();


            // ==========================================
            // 4. DỮ LIỆU CHI TIẾT CỦA SỰ KIỆN NÀY
            // ==========================================

            // A. Hạng Vé (Ticket Types)
            var ticketVip = new TicketType { Name = "Vé VIP (Khán đài A)", Price = 200000, Quantity = 50, Description = "Ghế nệm, bao gồm nước uống", EventId = superEvent.Id };
            var ticketStd = new TicketType { Name = "Vé Phổ Thông", Price = 50000, Quantity = 200, Description = "Khán đài B, C", EventId = superEvent.Id };
            context.TicketTypes.AddRange(ticketVip, ticketStd);
            await context.SaveChangesAsync();

            // B. Các Đội & Lịch Thi Đấu (Sport Module)
            var team1 = new Team { Name = "Dev United", CaptainName = "Dev Lead", EventId = superEvent.Id };
            var team2 = new Team { Name = "QA City", CaptainName = "Test Lead", EventId = superEvent.Id };
            var team3 = new Team { Name = "Design FC", CaptainName = "Art Director", EventId = superEvent.Id };
            var team4 = new Team { Name = "HR Real", CaptainName = "HR Manager", EventId = superEvent.Id };
            context.Teams.AddRange(team1, team2, team3, team4);
            await context.SaveChangesAsync();

            context.Matches.AddRange(
                new Match { EventId = superEvent.Id, TeamAId = team1.Id, TeamBId = team2.Id, RoundName = "Bán Kết 1", StartTime = superEvent.StartDate, Status = "Finished", ScoreA = 3, ScoreB = 1 }, // Dev thắng
                new Match { EventId = superEvent.Id, TeamAId = team3.Id, TeamBId = team4.Id, RoundName = "Bán Kết 2", StartTime = superEvent.StartDate.AddHours(2), Status = "Scheduled" }, // Chưa đá
                new Match { EventId = superEvent.Id, RoundName = "Chung Kết", StartTime = superEvent.StartDate.AddHours(4), Status = "Scheduled" } // Chưa có đội
            );

            // C. Phân công Nhân sự & Chấm công (HR Module)
            context.StaffAssignments.AddRange(
                new StaffAssignment { EventId = superEvent.Id, StaffId = users["staff1"].Id, Role = "Logistics" }, // Staff 1 làm hậu cần
                new StaffAssignment { EventId = superEvent.Id, StaffId = users["staff2"].Id, Role = "Media" }      // Staff 2 quay phim
            );
            // Staff 1 đã check-in đi làm
            context.StaffAttendances.Add(new StaffAttendance { EventId = superEvent.Id, StaffId = users["staff1"].Id, CheckInTime = DateTime.Now.AddHours(-1) });

            // D. Quản lý Công việc (Task Module - Kanban)
            var task1 = new TaskItem { EventId = superEvent.Id, Title = "Thuê trọng tài", Phase = "PreEvent", Status = "Done", Deadline = DateTime.Now.AddDays(-1), CompletedAt = DateTime.Now.AddDays(-1), ReportContent = "Đã thuê tổ trọng tài FIFA.", PerformanceRating = 5 };
            var task2 = new TaskItem { EventId = superEvent.Id, Title = "Setup âm thanh ánh sáng", Phase = "PreEvent", Status = "InProgress", Deadline = superEvent.StartDate.AddHours(-2) };
            var task3 = new TaskItem { EventId = superEvent.Id, Title = "Livestream trận chung kết", Phase = "DuringEvent", Status = "Pending", Deadline = superEvent.StartDate.AddHours(4) };
            context.Tasks.AddRange(task1, task2, task3);
            await context.SaveChangesAsync();

            // Gán việc cho Staff
            context.TaskAssignments.AddRange(
                new TaskAssignment { TaskId = task1.Id, StaffId = users["manager"].Id },
                new TaskAssignment { TaskId = task2.Id, StaffId = users["staff1"].Id },
                new TaskAssignment { TaskId = task3.Id, StaffId = users["staff2"].Id }
            );

            // E. Tài chính (Finance Module)
            // Nguồn thu: Tài trợ
            context.Sponsors.AddRange(
                new Sponsor { EventId = superEvent.Id, Name = "Pepsi Vietnam", Amount = 30000000, SponsorshipType = "Cash", IsReceived = true },
                new Sponsor { EventId = superEvent.Id, Name = "Sony Electronics", Amount = 15000000, SponsorshipType = "In-Kind", IsReceived = false }
            );
            // Chi phí: Budget chung
            context.Budgets.Add(new Budget { EventId = superEvent.Id, ItemName = "In Backdrop & Banner", Category = "Marketing", EstimatedCost = 5000000, ActualCost = 4500000, IsPaid = true });
            // Chi phí đặc thù: Giải thưởng
            context.ExpenseAwards.Add(new ExpenseAward { EventId = superEvent.Id, AwardName = "Huy chương Vàng (Bộ)", Quantity = 15, UnitPrice = 100000 });
            // Yêu cầu thanh toán
            context.PaymentRequests.Add(new PaymentRequest { EventId = superEvent.Id, Title = "Ứng tiền mua nước suối", Amount = 2000000, Category = "F&B", Status = "Pending", RequesterId = users["staff1"].Id });

            // F. Đăng ký & Vé (Registration Module)
            // User 1: Mua vé Khán giả (VIP) - Đã thanh toán
            context.Registrations.Add(new Registration
            {
                EventId = superEvent.Id,
                UserId = users["user1"].Id,
                Status = "Confirmed",
                TicketCode = "TICKET-VIP-001",
                TicketTypeId = ticketVip.Id,
                RegisterDate = DateTime.Now.AddDays(-2)
            });

            // User 2: Đăng ký làm Vận động viên (Đội Dev United)
            context.Registrations.Add(new Registration
            {
                EventId = superEvent.Id,
                UserId = users["user2"].Id,
                Status = "Confirmed",
                TicketCode = "PLAYER-DEV-09",
                TeamId = team1.Id,
                RegisterDate = DateTime.Now.AddDays(-1)
            });

            // G. Hậu cần (Logistics Module) - Xe đưa đón VĐV
            var bus = new Vehicle { Name = "Xe Chở Đội Dev", Capacity = 20, PlateNumber = "59A-999.99", EventId = superEvent.Id, DriverName = "Bác Tài Xế" };
            context.Vehicles.Add(bus);
            await context.SaveChangesAsync();

            // Xếp User 2 (VĐV) lên xe này
            var playerReg = await context.Registrations.FirstOrDefaultAsync(r => r.TicketCode == "PLAYER-DEV-09");
            if (playerReg != null) playerReg.VehicleId = bus.Id;

            // H. Feedback (Đánh giá từ quá khứ giả định)
            context.Feedbacks.Add(new Feedback
            {
                EventId = superEvent.Id,
                UserId = users["user1"].Id,
                OverallRating = 5,
                ContentRating = 5,
                TimeRating = 4,
                OrganizationRating = 5,
                Comment = "Tổ chức rất chuyên nghiệp, sân đẹp!",
                Sentiment = "Positive"
            });

            await context.SaveChangesAsync();
        }
    }
}