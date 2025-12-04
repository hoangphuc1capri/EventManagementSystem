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

            // --- 1. CLEAN & CHECK ---
            // Nếu đã có dữ liệu thì không seed nữa
            if (context.Users.Any()) return;

            // ==========================================
            // 2. TẠO ROLES & USERS (NHÂN SỰ ĐÔNG ĐẢO)
            // ==========================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var role in roleNames) await roleManager.CreateAsync(new IdentityRole(role));

            var users = new List<AppUser>();

            // Helper tạo user nhanh
            async Task CreateUser(string username, string name, string role)
            {
                var user = new AppUser
                {
                    UserName = username,
                    Email = username,
                    FullName = name,
                    EmailConfirmed = true,
                    AvatarUrl = $"https://ui-avatars.com/api/?name={name}&background=random&color=fff"
                };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users.Add(user);
            }

            await CreateUser("admin@ems.com", "System Admin", "Admin");
            await CreateUser("manager@ems.com", "Trần Quản Lý", "EventManager");

            // Tạo 3 Staff để demo chia việc
            await CreateUser("staff1@ems.com", "Nguyễn Văn A (Logistics)", "Staff");
            await CreateUser("staff2@ems.com", "Trần Thị B (Media)", "Staff");
            await CreateUser("staff3@ems.com", "Lê Văn C (Support)", "Staff");

            // Tạo 5 User để demo đăng ký đông
            await CreateUser("user1@ems.com", "Phạm Khách Hàng", "User");
            await CreateUser("user2@ems.com", "Hoàng VIP", "User");
            await CreateUser("user3@ems.com", "Lê Thúy", "User");
            await CreateUser("user4@ems.com", "Đặng Hùng", "User");
            await CreateUser("user5@ems.com", "Ngô Lan", "User");

            var manager = users.First(u => u.Email == "manager@ems.com");
            var staff1 = users.First(u => u.Email == "staff1@ems.com");
            var staff2 = users.First(u => u.Email == "staff2@ems.com");
            var staff3 = users.First(u => u.Email == "staff3@ems.com");

            // ==========================================
            // 3. MASTER DATA (PHÒNG & THIẾT BỊ)
            // ==========================================
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Location = "Tầng 5, Tòa A", Capacity = 1000, Description = "Hội trường lớn sang trọng, âm thanh vòm." },
                new Room { Name = "Innovation Lab", Location = "Tầng 2, Tòa B", Capacity = 50, Description = "Phòng workshop sáng tạo, bảng kính." },
                new Room { Name = "Sân vận động KTX", Location = "Khu Thể thao", Capacity = 5000, Description = "Sân cỏ nhân tạo, đèn chiếu sáng." },
                new Room { Name = "Sảnh Triển lãm SECC", Location = "Quận 7", Capacity = 2000, Description = "Không gian mở cho gian hàng." },
                new Room { Name = "Nhà máy Samsung", Location = "Khu Công nghệ cao", Capacity = 100, Description = "Khu vực tham quan dây chuyền sản xuất." }
            };
            context.Rooms.AddRange(rooms);
            await context.SaveChangesAsync();

            var equipments = new List<Equipment>
            {
                new Equipment { Name = "Micro Sennheiser", Quantity = 20, ImageUrl = "https://images.unsplash.com/photo-1590497579892-493392437341?w=200", Description = "Mic không dây cao cấp" },
                new Equipment { Name = "Máy chiếu 4K Sony", Quantity = 5, ImageUrl = "https://images.unsplash.com/photo-1535016120720-40c6874c3b1c?w=200" },
                new Equipment { Name = "Loa JBL Array", Quantity = 10, Description = "Hệ thống loa công suất lớn" },
                new Equipment { Name = "Áo giáp Team Building", Quantity = 100 },
                new Equipment { Name = "Bộ đàm Motorola", Quantity = 15 }
            };
            context.Equipments.AddRange(equipments);
            await context.SaveChangesAsync();

            // ==========================================
            // 4. TẠO CÁC SỰ KIỆN THEO TỪNG LOẠI
            // ==========================================

            // --- EVENT 1: HỘI THẢO CÔNG NGHỆ (WORKSHOP) ---
            var evtWorkshop = new Event
            {
                Name = "AI Revolution Summit 2025",
                Type = EventType.Workshop,
                Description = "Hội thảo chuyên sâu về tương lai của Trí tuệ nhân tạo và tác động đến lập trình viên.",
                ImageUrl = "https://images.unsplash.com/photo-1488590528505-98d2b5aba04b?auto=format&fit=crop&w=1000",
                StartDate = DateTime.Now.AddDays(5),
                EndDate = DateTime.Now.AddDays(5).AddHours(8),
                RoomId = rooms[0].Id,
                CreatorId = manager.Id,
                IsActive = true,
                EstimatedBudget = 200000000
            };
            context.Events.Add(evtWorkshop);
            await context.SaveChangesAsync();

            // Dữ liệu con cho Workshop
            context.Speakers.AddRange(
                new Speaker { Name = "Sam Altman", JobTitle = "CEO OpenAI", Bio = "Cha đẻ của ChatGPT", ImageUrl = "https://ui-avatars.com/api/?name=Sam+Altman&background=0D8ABC&color=fff" },
                new Speaker { Name = "Satya Nadella", JobTitle = "CEO Microsoft", Bio = "Lãnh đạo Microsoft Cloud", ImageUrl = "https://ui-avatars.com/api/?name=Satya+Nadella&background=random&color=fff" }
            );
            await context.SaveChangesAsync();

            var speakers = await context.Speakers.ToListAsync();
            context.EventSessions.AddRange(
                new EventSession { Title = "Check-in & Networking", StartTime = evtWorkshop.StartDate, EndTime = evtWorkshop.StartDate.AddHours(1), EventId = evtWorkshop.Id },
                new EventSession { Title = "Keynote: GPT-5", StartTime = evtWorkshop.StartDate.AddHours(1), EndTime = evtWorkshop.StartDate.AddHours(2), EventId = evtWorkshop.Id, SpeakerId = speakers[0].Id },
                new EventSession { Title = "Panel Discussion: AI Ethics", StartTime = evtWorkshop.StartDate.AddHours(2), EndTime = evtWorkshop.StartDate.AddHours(3), EventId = evtWorkshop.Id, SpeakerId = speakers[1].Id }
            );

            // --- EVENT 2: GIẢI BÓNG ĐÁ (SPORT) ---
            var evtSport = new Event
            {
                Name = "IT League Cup 2025",
                Type = EventType.Sport,
                Description = "Giải bóng đá thường niên cho khối công nghệ.",
                ImageUrl = "https://images.unsplash.com/photo-1579952363873-27f3bde9be2e?auto=format&fit=crop&w=1000",
                StartDate = DateTime.Now.AddDays(-2), // Đã bắt đầu
                EndDate = DateTime.Now.AddDays(10),
                RoomId = rooms[2].Id,
                CreatorId = manager.Id,
                IsActive = true,
                EstimatedBudget = 50000000
            };
            context.Events.Add(evtSport);
            await context.SaveChangesAsync();

            // Teams & Matches
            var teams = new List<Team>
            {
                new Team { Name = "Dev United", EventId = evtSport.Id, LogoUrl = "https://ui-avatars.com/api/?name=DU&background=ff0000&color=fff" },
                new Team { Name = "QA City", EventId = evtSport.Id, LogoUrl = "https://ui-avatars.com/api/?name=QA&background=0000ff&color=fff" },
                new Team { Name = "Design FC", EventId = evtSport.Id, LogoUrl = "https://ui-avatars.com/api/?name=DE&background=00ff00&color=fff" },
                new Team { Name = "HR Real", EventId = evtSport.Id, LogoUrl = "https://ui-avatars.com/api/?name=HR&background=ffff00&color=000" }
            };
            context.Teams.AddRange(teams);
            await context.SaveChangesAsync();

            context.Matches.AddRange(
                new Match { EventId = evtSport.Id, TeamAId = teams[0].Id, TeamBId = teams[1].Id, ScoreA = 2, ScoreB = 1, Status = "Finished", StartTime = DateTime.Now.AddDays(-1), RoundName = "Vòng Bảng" },
                new Match { EventId = evtSport.Id, TeamAId = teams[2].Id, TeamBId = teams[3].Id, ScoreA = 0, ScoreB = 0, Status = "Finished", StartTime = DateTime.Now.AddDays(-1), RoundName = "Vòng Bảng" },
                new Match { EventId = evtSport.Id, TeamAId = teams[0].Id, TeamBId = teams[2].Id, ScoreA = 0, ScoreB = 0, Status = "Live", StartTime = DateTime.Now, RoundName = "Bán kết 1" }, // Đang đá
                new Match { EventId = evtSport.Id, TeamAId = teams[1].Id, TeamBId = teams[3].Id, ScoreA = 0, ScoreB = 0, Status = "Scheduled", StartTime = DateTime.Now.AddDays(1), RoundName = "Bán kết 2" }
            );

            // --- EVENT 3: TRIỂN LÃM CÔNG NGHỆ (EXHIBITION) ---
            var evtExpo = new Event
            {
                Name = "Vietnam Tech Expo 2025",
                Type = EventType.Exhibition,
                Description = "Triển lãm thiết bị điện tử tiêu dùng lớn nhất Việt Nam.",
                ImageUrl = "https://images.unsplash.com/photo-1531058020387-3be344556be6?auto=format&fit=crop&w=1000",
                StartDate = DateTime.Now.AddDays(20),
                EndDate = DateTime.Now.AddDays(22),
                RoomId = rooms[3].Id,
                CreatorId = manager.Id,
                IsActive = true,
                EstimatedBudget = 500000000
            };
            context.Events.Add(evtExpo);
            await context.SaveChangesAsync();

            var exhibitors = new List<Exhibitor>
            {
                new Exhibitor { CompanyName = "Samsung", ContactPerson = "Mr. Lee", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/2/24/Samsung_Logo.svg" },
                new Exhibitor { CompanyName = "Apple", ContactPerson = "Tim Cook", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/f/fa/Apple_logo_black.svg" },
                new Exhibitor { CompanyName = "Sony", ContactPerson = "Mr. Yoshida", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/c/ca/Sony_logo.svg" }
            };
            context.Exhibitors.AddRange(exhibitors);
            await context.SaveChangesAsync();

            context.Booths.AddRange(
                new Booth { Name = "A-01", Category = "VIP", Price = 50000000, EventId = evtExpo.Id, Status = "Booked", ExhibitorId = exhibitors[0].Id },
                new Booth { Name = "A-02", Category = "VIP", Price = 50000000, EventId = evtExpo.Id, Status = "Booked", ExhibitorId = exhibitors[1].Id },
                new Booth { Name = "B-01", Category = "Standard", Price = 20000000, EventId = evtExpo.Id, Status = "Available" },
                new Booth { Name = "B-02", Category = "Standard", Price = 20000000, EventId = evtExpo.Id, Status = "Available" }
            );

            // --- EVENT 4: THAM QUAN NHÀ MÁY (INDUSTRIAL VISIT) ---
            var evtVisit = new Event
            {
                Name = "Tham Quan Nhà Máy Samsung",
                Type = EventType.IndustrialVisit,
                Description = "Chuyến đi thực tế dành cho sinh viên năm cuối ngành Điện tử.",
                ImageUrl = "https://images.unsplash.com/photo-1565514020176-db93774828ca?auto=format&fit=crop&w=1000",
                StartDate = DateTime.Now.AddDays(2),
                EndDate = DateTime.Now.AddDays(2).AddHours(5),
                RoomId = rooms[4].Id,
                CreatorId = manager.Id,
                IsActive = true,
                EstimatedBudget = 10000000,
                SafetyRules = "Yêu cầu mặc quần dài, giày kín mũi. Mang theo CCCD gốc."
            };
            context.Events.Add(evtVisit);
            await context.SaveChangesAsync();

            var vehicles = new List<Vehicle>
            {
                new Vehicle { Name = "Xe số 1", PlateNumber = "29B-123.45", Capacity = 45, DriverName = "Bác Tài A", EventId = evtVisit.Id },
                new Vehicle { Name = "Xe số 2", PlateNumber = "29B-678.90", Capacity = 45, DriverName = "Bác Tài B", EventId = evtVisit.Id }
            };
            context.Vehicles.AddRange(vehicles);
            await context.SaveChangesAsync();

            // Lộ trình tham quan
            context.EventSessions.AddRange(
                new EventSession { Title = "Tập trung tại cổng trường", StartTime = evtVisit.StartDate, EndTime = evtVisit.StartDate.AddMinutes(30), EventId = evtVisit.Id },
                new EventSession { Title = "Di chuyển đến nhà máy", StartTime = evtVisit.StartDate.AddMinutes(30), EndTime = evtVisit.StartDate.AddHours(1.5), EventId = evtVisit.Id },
                new EventSession { Title = "Tham quan dây chuyền", StartTime = evtVisit.StartDate.AddHours(1.5), EndTime = evtVisit.StartDate.AddHours(3.5), EventId = evtVisit.Id }
            );

            // --- EVENT 5: TEAM BUILDING (Đã kết thúc) ---
            var evtTeam = new Event
            {
                Name = "Summer Vibes 2024",
                Type = EventType.TeamBuilding,
                Description = "Hoạt động gắn kết đội ngũ tại bãi biển.",
                ImageUrl = "https://images.unsplash.com/photo-1531338622191-170a48037b37?auto=format&fit=crop&w=1000",
                StartDate = DateTime.Now.AddDays(-10),
                EndDate = DateTime.Now.AddDays(-10).AddHours(6),
                RoomId = rooms[2].Id,
                CreatorId = manager.Id,
                IsActive = true,
                EstimatedBudget = 30000000
            };
            context.Events.Add(evtTeam);
            await context.SaveChangesAsync();

            // Games
            var games = new List<Game>
            {
                new Game { Name = "Kéo co", MaxPoints = 100, EventId = evtTeam.Id },
                new Game { Name = "Nhảy bao bố", MaxPoints = 50, EventId = evtTeam.Id }
            };
            context.Games.AddRange(games);

            // Teams cho TeamBuilding
            var tbTeams = new List<Team>
            {
                new Team { Name = "Team Hổ Báo", EventId = evtTeam.Id },
                new Team { Name = "Team Sóc Nâu", EventId = evtTeam.Id }
            };
            context.Teams.AddRange(tbTeams);
            await context.SaveChangesAsync();

            // Điểm số
            context.GameScores.AddRange(
                new GameScore { GameId = games[0].Id, TeamId = tbTeams[0].Id, Score = 100 },
                new GameScore { GameId = games[0].Id, TeamId = tbTeams[1].Id, Score = 80 },
                new GameScore { GameId = games[1].Id, TeamId = tbTeams[0].Id, Score = 40 },
                new GameScore { GameId = games[1].Id, TeamId = tbTeams[1].Id, Score = 50 }
            );

            // ==========================================
            // 5. DỮ LIỆU VẬN HÀNH (TASK, BUDGET, USER, INCIDENT...)
            // ==========================================

            // --- Phân công Staff ---
            context.StaffAssignments.AddRange(
                new StaffAssignment { EventId = evtWorkshop.Id, StaffId = staff1.Id, Role = "Logistics" },
                new StaffAssignment { EventId = evtWorkshop.Id, StaffId = staff2.Id, Role = "Media" },
                new StaffAssignment { EventId = evtSport.Id, StaffId = staff3.Id, Role = "Referee" },
                new StaffAssignment { EventId = evtVisit.Id, StaffId = staff1.Id, Role = "Coordinator" }
            );

            // --- Giao Task (Có cả task nhiều người) ---
            var task1 = new TaskItem { Title = "Thiết kế Backdrop", Deadline = evtWorkshop.StartDate.AddDays(-2), EventId = evtWorkshop.Id, Phase = "PreEvent", Status = "Done", CompletedAt = DateTime.Now.AddDays(-3), ReportContent = "Đã in xong, chờ treo." };
            var task2 = new TaskItem { Title = "Check-in khách VIP", Deadline = evtWorkshop.StartDate, EventId = evtWorkshop.Id, Phase = "DuringEvent", Status = "Pending" };

            context.Tasks.AddRange(task1, task2);
            await context.SaveChangesAsync();

            context.TaskAssignments.AddRange(
                new TaskAssignment { TaskId = task1.Id, StaffId = staff2.Id },
                new TaskAssignment { TaskId = task2.Id, StaffId = staff1.Id },
                new TaskAssignment { TaskId = task2.Id, StaffId = staff3.Id } // Task chung
            );

            // --- Ngân sách ---
            context.Budgets.AddRange(
                new Budget { ItemName = "Thuê địa điểm", EstimatedCost = 50000000, ActualCost = 50000000, EventId = evtWorkshop.Id },
                new Budget { ItemName = "Teabreak", EstimatedCost = 20000000, ActualCost = 22000000, EventId = evtWorkshop.Id },
                new Budget { ItemName = "Trọng tài", EstimatedCost = 5000000, ActualCost = 5000000, EventId = evtSport.Id }
            );

            // --- Đăng ký & Xe ---
            context.Registrations.AddRange(
                new Registration { EventId = evtWorkshop.Id, UserId = users[4].Id, Status = "Confirmed", TicketCode = Guid.NewGuid().ToString() }, // User 1
                new Registration { EventId = evtWorkshop.Id, UserId = users[5].Id, Status = "CheckedIn", TicketCode = Guid.NewGuid().ToString() }, // User 2
                new Registration { EventId = evtVisit.Id, UserId = users[4].Id, Status = "Confirmed", TicketCode = Guid.NewGuid().ToString(), VehicleId = vehicles[0].Id, HasAgreedToSafetyRules = true },
                new Registration { EventId = evtVisit.Id, UserId = users[5].Id, Status = "WaitingList", TicketCode = Guid.NewGuid().ToString() }
            );

            // --- Feedback (Cho sự kiện Team Building đã xong) ---
            context.Feedbacks.AddRange(
                new Feedback { EventId = evtTeam.Id, UserId = users[4].Id, OverallRating = 5, ContentRating = 5, TimeRating = 4, OrganizationRating = 5, Comment = "Vui quá xá!", Sentiment = "Positive" },
                new Feedback { EventId = evtTeam.Id, UserId = users[5].Id, OverallRating = 3, ContentRating = 4, TimeRating = 2, OrganizationRating = 3, Comment = "Trời nắng quá mệt.", Sentiment = "Negative" }
            );

            // --- Sự cố ---
            context.Incidents.Add(new Incident
            {
                Title = "Micro số 2 bị rè",
                Description = "Mic của MC thỉnh thoảng mất tín hiệu.",
                Severity = "Medium",
                ReportedTime = DateTime.Now.AddHours(-1),
                EventId = evtWorkshop.Id,
                ReportedByUserId = staff1.Id,
                IsResolved = false
            });

            // --- Chấm công ---
            context.StaffAttendances.Add(new StaffAttendance
            {
                EventId = evtWorkshop.Id,
                StaffId = staff1.Id,
                CheckInTime = DateTime.Now.AddHours(-2)
            });

            await context.SaveChangesAsync();
        }
    }
}