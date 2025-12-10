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

            // 1. KIỂM TRA DATABASE
            context.Database.EnsureCreated();
            if (context.Users.Any()) return;

            // =============================================================
            // 2. TẠO ROLES & USERS
            // =============================================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var role in roleNames)
                if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

            var users = new Dictionary<string, AppUser>();

            async Task CreateUser(string key, string name, string role)
            {
                var user = new AppUser { UserName = $"{key}@ems.com", Email = $"{key}@ems.com", FullName = name, EmailConfirmed = true };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users[key] = user;
            }

            await CreateUser("admin", "System Administrator", "Admin");
            await CreateUser("manager", "Trần Quản Lý (PM)", "EventManager");
            await CreateUser("staff1", "Nguyễn Văn A (Logistics)", "Staff");
            await CreateUser("staff2", "Lê Thị B (Media)", "Staff");
            await CreateUser("staff3", "Phạm Văn C (Security)", "Staff");
            await CreateUser("user1", "Khách Hàng Vip", "User");
            await CreateUser("user2", "Sinh Viên Năng Động", "User");
            await CreateUser("user3", "Người Yêu Thể Thao", "User");

            await context.SaveChangesAsync();

            // =============================================================
            // 3. MASTER DATA (PHÒNG & THIẾT BỊ)
            // =============================================================
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Capacity = 500, Location = "Tầng 5, Tòa nhà A", Description = "Hội trường sang trọng, âm thanh vòm." },
                new Room { Name = "Sân vận động Khu F", Capacity = 2000, Location = "Khu Thể thao", Description = "Sân cỏ nhân tạo, có khán đài." },
                new Room { Name = "Sảnh Triển lãm Center", Capacity = 1000, Location = "Tầng G", Description = "Không gian mở, thích hợp dựng Booth." },
                new Room { Name = "Phòng họp 101", Capacity = 50, Location = "Tầng 1", Description = "Phòng họp nhỏ, máy chiếu 4K." }
            };
            context.Rooms.AddRange(rooms);

            var eqMic = new Equipment { Name = "Micro Shure SM58", Brand = "Shure", Category = EquipmentCategory.Audio, Description = "Mic không dây sự kiện", ImageUrl = "https://images.unsplash.com/photo-1521336575822-6da63fb45455" };
            var eqCam = new Equipment { Name = "Camera Sony Alpha", Brand = "Sony", Category = EquipmentCategory.Visual, Description = "Máy quay 4K", ImageUrl = "https://images.unsplash.com/photo-1516035069371-29a1b244cc32" };
            var eqTable = new Equipment { Name = "Bàn tròn sự kiện", Brand = "Hoa Phat", Category = EquipmentCategory.Furniture, Description = "Bàn tiệc 1.2m" };

            context.Equipments.AddRange(eqMic, eqCam, eqTable);
            await context.SaveChangesAsync();

            void GenerateUnits(Equipment eq, int qty, string prefix)
            {
                for (int i = 1; i <= qty; i++)
                {
                    context.EquipmentUnits.Add(new EquipmentUnit { EquipmentId = eq.Id, UnitCode = $"{prefix}-{i:000}", Status = UnitStatus.Available, SerialNumber = Guid.NewGuid().ToString().Substring(0, 8).ToUpper() });
                }
            }
            GenerateUnits(eqMic, 10, "MIC");
            GenerateUnits(eqCam, 5, "CAM");
            GenerateUnits(eqTable, 50, "TAB");
            await context.SaveChangesAsync();

            // =============================================================
            // 4. TẠO SỰ KIỆN & DỮ LIỆU LIÊN QUAN
            // =============================================================

            // --- EVENT 1: SPORT ---
            var sportEvent = new Event { Name = "EMS Tech Football Cup 2025", Type = EventType.Sport, Description = "Giải bóng đá thường niên.", StartDate = DateTime.Now.AddDays(5), EndDate = DateTime.Now.AddDays(5).AddHours(4), RoomId = rooms[1].Id, CreatorId = users["manager"].Id, IsActive = true, GrantAmount = 20000000, TicketPrice = 50000 };
            context.Events.Add(sportEvent);
            await context.SaveChangesAsync();

            // Teams & Matches
            var teamA = new Team { Name = "Dev United", EventId = sportEvent.Id, CaptainName = "Mr. Code" };
            var teamB = new Team { Name = "QA City", EventId = sportEvent.Id, CaptainName = "Ms. Bug" };
            var teamC = new Team { Name = "Design FC", EventId = sportEvent.Id, CaptainName = "Mr. Art" };
            var teamD = new Team { Name = "HR Real", EventId = sportEvent.Id, CaptainName = "Ms. People" };
            context.Teams.AddRange(teamA, teamB, teamC, teamD);
            await context.SaveChangesAsync();
            context.Matches.AddRange(
                new Match { EventId = sportEvent.Id, TeamAId = teamA.Id, TeamBId = teamB.Id, RoundName = "Vòng Bảng", StartTime = sportEvent.StartDate, Status = "Finished", ScoreA = 2, ScoreB = 1 },
                new Match { EventId = sportEvent.Id, TeamAId = teamC.Id, TeamBId = teamD.Id, RoundName = "Vòng Bảng", StartTime = sportEvent.StartDate.AddHours(1), Status = "Scheduled" }
            );
            context.Registrations.Add(new Registration { EventId = sportEvent.Id, UserId = users["user1"].Id, Status = "Confirmed", TicketCode = "TICKET-SPORT-01" });
            context.ExpenseAwards.Add(new ExpenseAward { EventId = sportEvent.Id, AwardName = "Cúp Vô Địch", UnitPrice = 5000000 });

            // --- EVENT 2: VISIT ---
            var visitEvent = new Event { Name = "Tham Quan Nhà Máy Samsung", Type = EventType.IndustrialVisit, Description = "Chuyến đi thực tế.", StartDate = DateTime.Now.AddDays(2), EndDate = DateTime.Now.AddDays(2).AddHours(5), RoomId = rooms[3].Id, CreatorId = users["manager"].Id, IsActive = true, SafetyRules = "Mặc quần dài, mang giày kín." };
            context.Events.Add(visitEvent);
            await context.SaveChangesAsync();

            var bus1 = new Vehicle { Name = "Bus #1", Capacity = 45, PlateNumber = "29B-12345", EventId = visitEvent.Id, DriverName = "Bác Tài A" };
            context.Vehicles.Add(bus1);
            context.EventSessions.Add(new EventSession { Title = "Tập trung", StartTime = visitEvent.StartDate, EndTime = visitEvent.StartDate.AddMinutes(30), EventId = visitEvent.Id, Location = "Sảnh A" });
            await context.SaveChangesAsync();
            context.Registrations.Add(new Registration { EventId = visitEvent.Id, UserId = users["user3"].Id, Status = "Confirmed", TicketCode = "VISIT-001", VehicleId = bus1.Id, HasAgreedToSafetyRules = true });

            // --- EVENT 3: EXHIBITION ---
            var expoEvent = new Event { Name = "Vietnam Tech Expo 2025", Type = EventType.Exhibition, Description = "Triển lãm công nghệ.", StartDate = DateTime.Now.AddDays(20), EndDate = DateTime.Now.AddDays(22), RoomId = rooms[2].Id, CreatorId = users["manager"].Id, IsActive = true };
            context.Events.Add(expoEvent);
            await context.SaveChangesAsync();

            var company1 = new Exhibitor { CompanyName = "FPT Software", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/1/11/FPT_logo_2010.svg" };
            context.Exhibitors.Add(company1);
            await context.SaveChangesAsync();
            context.Booths.Add(new Booth { Name = "A-01", Category = "VIP", Price = 20000000, Status = "Booked", EventId = expoEvent.Id, ExhibitorId = company1.Id });

            // =============================================================
            // 5. DỮ LIỆU VẬN HÀNH (SỬA LẠI PHẦN TASK ĐỂ KHÔNG BỊ LỖI)
            // =============================================================

            // Phân công Staff
            context.StaffAssignments.AddRange(
                new StaffAssignment { EventId = sportEvent.Id, StaffId = users["staff1"].Id, Role = "Logistics" },
                new StaffAssignment { EventId = sportEvent.Id, StaffId = users["staff2"].Id, Role = "Media" }
            );
            await context.SaveChangesAsync();

            // --- TẠO TASK (KHÔNG DÙNG AssigneeId NỮA) ---
            var task1 = new TaskItem { EventId = sportEvent.Id, Title = "Kẻ vạch sân bóng", Phase = "PreEvent", Status = "Done", Deadline = DateTime.Now.AddDays(-1) };
            var task2 = new TaskItem { EventId = sportEvent.Id, Title = "Livestream trận khai mạc", Phase = "DuringEvent", Status = "Pending", Deadline = sportEvent.StartDate };
            var task3 = new TaskItem { EventId = sportEvent.Id, Title = "Check-in khán giả", Phase = "DuringEvent", Status = "InProgress", Deadline = sportEvent.StartDate };

            context.Tasks.AddRange(task1, task2, task3);
            await context.SaveChangesAsync(); // Lưu để lấy TaskId

            // --- GÁN TASK CHO NHÂN VIÊN (BẢNG TRUNG GIAN) ---
            context.TaskAssignments.AddRange(
                new TaskAssignment { TaskId = task1.Id, StaffId = users["staff1"].Id }, // Staff1 làm Task1
                new TaskAssignment { TaskId = task2.Id, StaffId = users["staff2"].Id }, // Staff2 làm Task2
                new TaskAssignment { TaskId = task3.Id, StaffId = users["staff1"].Id }, // Staff1 làm Task3
                new TaskAssignment { TaskId = task3.Id, StaffId = users["staff2"].Id }  // Staff2 CÙNG làm Task3 (Nhiều người)
            );

            // Ngân sách & Thanh toán
            context.Budgets.Add(new Budget { EventId = sportEvent.Id, ItemName = "Thuê trọng tài", EstimatedCost = 2000000, ActualCost = 2000000, Category = "Staff", IsPaid = true });

            context.PaymentRequests.Add(new PaymentRequest
            {
                EventId = sportEvent.Id,
                Title = "Thanh toán tiền nước uống",
                Amount = 500000,
                Category = "F&B",
                Status = "Approved",
                RequesterId = users["staff1"].Id,
                CreatedAt = DateTime.Now
            });

            context.Feedbacks.Add(new Feedback
            {
                EventId = sportEvent.Id,
                UserId = users["user1"].Id,
                OverallRating = 5,
                ContentRating = 4,
                TimeRating = 5,
                OrganizationRating = 5,
                Comment = "Trận đấu quá kịch tính! Tổ chức tốt.",
                Sentiment = "Positive"
            });

            await context.SaveChangesAsync();
        }
    }
}