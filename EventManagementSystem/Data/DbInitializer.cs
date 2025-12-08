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
            var sentimentService = new Services.SentimentService();

            if (context.Users.Any()) return;

            // === 1. TẠO ROLES ===
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var roleName in roleNames) await roleManager.CreateAsync(new IdentityRole(roleName));

            // === 2. TẠO TÀI KHOẢN MẪU ===
            var users = new Dictionary<string, AppUser>();
            users["admin"] = new AppUser { UserName = "admin@evensys.com", Email = "admin@evensys.com", FullName = "System Administrator", EmailConfirmed = true };
            users["manager"] = new AppUser { UserName = "manager@evensys.com", Email = "manager@evensys.com", FullName = "An Nguyen (Manager)", EmailConfirmed = true };
            users["staff1"] = new AppUser { UserName = "staff1@evensys.com", Email = "staff1@evensys.com", FullName = "Ba Tran (Staff)", EmailConfirmed = true };
            users["staff2"] = new AppUser { UserName = "staff2@evensys.com", Email = "staff2@evensys.com", FullName = "Cuc Le (Staff)", EmailConfirmed = true };
            users["user1"] = new AppUser { UserName = "user1@evensys.com", Email = "user1@evensys.com", FullName = "Dung Vo (User)", EmailConfirmed = true };
            users["user2"] = new AppUser { UserName = "user2@evensys.com", Email = "user2@evensys.com", FullName = "Lan Pham (User)", EmailConfirmed = true };

            await userManager.CreateAsync(users["admin"], "Password@123"); await userManager.AddToRoleAsync(users["admin"], "Admin");
            await userManager.CreateAsync(users["manager"], "Password@123"); await userManager.AddToRolesAsync(users["manager"], new[] { "EventManager", "Staff" });
            await userManager.CreateAsync(users["staff1"], "Password@123"); await userManager.AddToRoleAsync(users["staff1"], "Staff");
            await userManager.CreateAsync(users["staff2"], "Password@123"); await userManager.AddToRoleAsync(users["staff2"], "Staff");
            await userManager.CreateAsync(users["user1"], "Password@123"); await userManager.AddToRoleAsync(users["user1"], "User");
            await userManager.CreateAsync(users["user2"], "Password@123"); await userManager.AddToRoleAsync(users["user2"], "User");

            await context.SaveChangesAsync();

            // === 3. TẠO PHÒNG & THIẾT BỊ (NHIỀU HƠN) ===
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Capacity = 1000, Location = "Floor 1, Convention Center" },
                new Room { Name = "Sapphire Hall", Capacity = 300, Location = "Floor 2, Convention Center" },
                new Room { Name = "Meeting Room 101", Capacity = 20, Location = "Office Building" },
                new Room { Name = "Meeting Room 102", Capacity = 20, Location = "Office Building" },
                new Room { Name = "Innovation Hub", Capacity = 80, Location = "Tech Park" },
                new Room { Name = "Main Stadium", Capacity = 5000, Location = "Sports Complex" },
                new Room { Name = "Outdoor Stage", Capacity = 1500, Location = "Central Park" },
                new Room { Name = "Exhibition Hall A", Capacity = 2000, Location = "Expo Center" },
                new Room { Name = "Exhibition Hall B", Capacity = 2000, Location = "Expo Center" },
                new Room { Name = "Rooftop Bar", Capacity = 100, Location = "Hotel Skydeck" }
            };
            context.Rooms.AddRange(rooms);

            var equipments = new List<Equipment>
            {
                new Equipment { Name = "Wireless Mic (Handheld)", Quantity = 30 },
                new Equipment { Name = "Lavalier Mic (Clip-on)", Quantity = 15 },
                new Equipment { Name = "4K Laser Projector", Quantity = 8 },
                new Equipment { Name = "LED Screen (P3)", Quantity = 20 },
                new Equipment { Name = "JBL Sound System (Large)", Quantity = 4 },
                new Equipment { Name = "JBL Sound System (Small)", Quantity = 10 },
                new Equipment { Name = "Stage Lighting Set", Quantity = 6 },
                new Equipment { Name = "Check-in Laptop", Quantity = 10 },
                new Equipment { Name = "Standing Banner (Roll-up)", Quantity = 50 },
                new Equipment { Name = "Flipchart & Pens", Quantity = 20 },
                new Equipment { Name = "Portable Stage Module (2x2m)", Quantity = 20 },
                new Equipment { Name = "Walkie Talkie", Quantity = 30 },
                new Equipment { Name = "Podium", Quantity = 5 },
                new Equipment { Name = "Reception Desk", Quantity = 5 },
                new Equipment { Name = "Pipe and Drape System", Quantity = 10 }
            };
            context.Equipments.AddRange(equipments);
            await context.SaveChangesAsync();

            // === 4. TẠO 5 SỰ KIỆN CỰC KỲ CHI TIẾT ===

            // --- EVENT 1: TECH SUMMIT (WORKSHOP - SỰ KIỆN CHÍNH ĐỂ DEMO) ---
            var techSummit = new Event { Name = "Vietnam AI Summit 2025", Type = EventType.Workshop, Description = "The largest AI conference in Vietnam, bringing together top researchers, engineers, and business leaders to explore the future of Artificial Intelligence.", StartDate = DateTime.Now.AddDays(21), EndDate = DateTime.Now.AddDays(21).AddHours(8), RoomId = rooms[0].Id, CreatorId = users["manager"].Id, GrantAmount = 250000000, TicketPrice = 500000, ImageUrl = "https://images.unsplash.com/photo-1540575467063-178a50c2df87" };
            context.Events.Add(techSummit); await context.SaveChangesAsync();

            // Tài trợ cho Tech Summit
            context.Sponsors.AddRange(
                new Sponsor { Name = "FPT Corporation", Amount = 150000000, SponsorshipType = "Cash", IsReceived = true, EventId = techSummit.Id },
                new Sponsor { Name = "Microsoft Vietnam", Amount = 80000000, SponsorshipType = "Cash", IsReceived = false, EventId = techSummit.Id }
            );
            // Phân công Staff
            context.StaffAssignments.AddRange(
                new StaffAssignment { EventId = techSummit.Id, StaffId = users["staff1"].Id, Role = "Technical" },
                new StaffAssignment { EventId = techSummit.Id, StaffId = users["staff2"].Id, Role = "Reception" },
                new StaffAssignment { EventId = techSummit.Id, StaffId = users["manager"].Id, Role = "Coordinator" }
            );
            // Giao Task (Rất nhiều)
            var task1 = new TaskItem { Title = "Confirm keynote speakers", Deadline = techSummit.StartDate.AddDays(-30), Status = "Done", EventId = techSummit.Id, Phase = "PreEvent", ReportContent = "All 3 speakers confirmed via email." };
            var task2 = new TaskItem { Title = "Design event backdrop & banners", Deadline = techSummit.StartDate.AddDays(-14), Status = "Done", EventId = techSummit.Id, Phase = "PreEvent", ReportContent = "Final design sent to printing house." };
            var task3 = new TaskItem { Title = "Launch social media campaign", Deadline = techSummit.StartDate.AddDays(-20), Status = "InProgress", EventId = techSummit.Id, Phase = "PreEvent" };
            var task4 = new TaskItem { Title = "Setup sound system & projectors", Deadline = techSummit.StartDate.AddHours(-2), Status = "Pending", EventId = techSummit.Id, Phase = "PreEvent" };
            var task5 = new TaskItem { Title = "Manage check-in desk A", Deadline = techSummit.StartDate.AddHours(2), Status = "Pending", EventId = techSummit.Id, Phase = "DuringEvent" };
            context.Tasks.AddRange(task1, task2, task3, task4, task5); await context.SaveChangesAsync();
            context.TaskAssignments.AddRange(new TaskAssignment { TaskId = task1.Id, StaffId = users["manager"].Id }, new TaskAssignment { TaskId = task2.Id, StaffId = users["staff1"].Id }, new TaskAssignment { TaskId = task3.Id, StaffId = users["staff2"].Id });

            // Ngân sách & Chi phí
            context.Budgets.Add(new Budget { EventId = techSummit.Id, ItemName = "Venue Rental", Category = "Logistics", EstimatedCost = 80000000, ActualCost = 80000000, IsPaid = true });
            context.ExpenseSpeakers.Add(new ExpenseSpeaker { EventId = techSummit.Id, SpeakerName = "Prof. Ho Tu Bao", Salary = 20000000, TravelCost = 2000000 });
            context.PaymentRequests.Add(new PaymentRequest { EventId = techSummit.Id, Title = "Pay speaker travel fee", Amount = 2000000, RequesterId = users["manager"].Id, Status = "Pending" });

            // Lịch trình
            context.EventSessions.AddRange(new EventSession { EventId = techSummit.Id, Title = "Opening Ceremony & Keynote 1", StartTime = techSummit.StartDate, EndTime = techSummit.StartDate.AddHours(1) }, new EventSession { EventId = techSummit.Id, Title = "Panel Discussion: AI Ethics", StartTime = techSummit.StartDate.AddHours(1), EndTime = techSummit.StartDate.AddHours(2) });

            // Đăng ký (lấp gần đầy, tạo waiting list)
            for (int i = 0; i < 498; i++) context.Registrations.Add(new Registration { EventId = techSummit.Id, UserId = users["user1"].Id, Status = "Confirmed" });
            context.Registrations.Add(new Registration { EventId = techSummit.Id, UserId = users["user2"].Id, Status = "WaitingList" });

            // --- EVENT 2: SPORT (Đã kết thúc) ---
            var sportEvent = new Event { Name = "IT Champions League", Type = EventType.Sport, Description = "The annual football tournament for tech companies.", StartDate = DateTime.Now.AddDays(-10), EndDate = DateTime.Now.AddDays(-10).AddHours(6), RoomId = rooms[5].Id, CreatorId = users["manager"].Id, GrantAmount = 50000000, TicketPrice = 100000, ImageUrl = "https://images.unsplash.com/photo-1579952363873-27f3bade9f55" };
            context.Events.Add(sportEvent); await context.SaveChangesAsync();
            var team1 = new Team { Name = "Dev United", EventId = sportEvent.Id, LogoUrl = "https://ui-avatars.com/api/?name=DU&background=D22B2B&color=fff" };
            var team2 = new Team { Name = "QA City", EventId = sportEvent.Id, LogoUrl = "https://ui-avatars.com/api/?name=QA&background=2B2BD2&color=fff" };
            var team3 = new Team { Name = "Design FC", EventId = sportEvent.Id, LogoUrl = "https://ui-avatars.com/api/?name=DE&background=2BD22B&color=fff" };
            context.Teams.AddRange(team1, team2, team3); await context.SaveChangesAsync();
            context.Matches.AddRange(new Match { EventId = sportEvent.Id, RoundName = "Semi-final 1", TeamAId = team1.Id, TeamBId = team2.Id, Status = "Finished", ScoreA = 2, ScoreB = 1 }, new Match { EventId = sportEvent.Id, RoundName = "Final", TeamAId = team1.Id, TeamBId = team3.Id, Status = "Finished", ScoreA = 3, ScoreB = 1 });
            context.ExpenseAwards.Add(new ExpenseAward { EventId = sportEvent.Id, AwardName = "Champion Prize", UnitPrice = 20000000 });
            context.Registrations.Add(new Registration { EventId = sportEvent.Id, UserId = users["user1"].Id, Status = "CheckedIn" });
            var fbSport = new Feedback { EventId = sportEvent.Id, UserId = users["user1"].Id, OverallRating = 5, ContentRating = 5, OrganizationRating = 4, TimeRating = 5, Comment = "Great tournament!" };
            fbSport.Sentiment = sentimentService.AnalyzeSentiment(fbSport.Comment); context.Feedbacks.Add(fbSport);

            // --- EVENT 3: EXHIBITION (Đang diễn ra) ---
            var expoEvent = new Event { Name = "Vietnam Auto Expo", Type = EventType.Exhibition, Description = "The largest motor show of the year.", StartDate = DateTime.Now.AddHours(-3), EndDate = DateTime.Now.AddDays(1), RoomId = rooms[7].Id, CreatorId = users["manager"].Id, ImageUrl = "https://images.unsplash.com/photo-1553531384-411a247ccd73" };
            context.Events.Add(expoEvent); await context.SaveChangesAsync();
            var vinfast = new Exhibitor { CompanyName = "VinFast" };
            var toyota = new Exhibitor { CompanyName = "Toyota" };
            context.Exhibitors.AddRange(vinfast, toyota); await context.SaveChangesAsync();
            context.Booths.AddRange(new Booth { Name = "V-01", Category = "VIP", EventId = expoEvent.Id, Status = "Booked", ExhibitorId = vinfast.Id }, new Booth { Name = "T-01", Category = "Standard", EventId = expoEvent.Id, Status = "Booked", ExhibitorId = toyota.Id }, new Booth { Name = "T-02", Category = "Standard", EventId = expoEvent.Id, Status = "Available" });
            context.Incidents.Add(new Incident { EventId = expoEvent.Id, Title = "Power outage at Hall B", ReportedByUserId = users["staff1"].Id, Severity = "High" });

            // --- EVENT 4: INDUSTRIAL VISIT (Sắp diễn ra) ---
            var visitEvent = new Event { Name = "Samsung Factory Tour", Type = EventType.IndustrialVisit, Description = "Explore the assembly line of Samsung's latest products.", StartDate = DateTime.Now.AddDays(7), EndDate = DateTime.Now.AddDays(7).AddHours(5), RoomId = rooms[4].Id, CreatorId = users["manager"].Id, SafetyRules = "Safety shoes and helmet are mandatory.", ImageUrl = "https://images.unsplash.com/photo-1620712943543-95fc69afd524" };
            context.Events.Add(visitEvent); await context.SaveChangesAsync();
            var bus = new Vehicle { Name = "45-seater Bus", Capacity = 45, PlateNumber = "51A-99999", EventId = visitEvent.Id };
            context.Vehicles.Add(bus);
            context.ExpenseLogistics.Add(new ExpenseLogistic { EventId = visitEvent.Id, ItemName = "Bus Rental", Cost = 5000000 });

            // --- EVENT 5: TEAM BUILDING (Đã kết thúc) ---
            var teamBuildingEvent = new Event { Name = "Company Annual Retreat", Type = EventType.TeamBuilding, Description = "Fun activities and bonding.", StartDate = DateTime.Now.AddDays(-60), EndDate = DateTime.Now.AddDays(-58), RoomId = rooms[6].Id, CreatorId = users["manager"].Id, ImageUrl = "https://images.unsplash.com/photo-1531338622191-170a48037b37" };
            context.Events.Add(teamBuildingEvent); await context.SaveChangesAsync();
            var teamX = new Team { Name = "Red Eagles", EventId = teamBuildingEvent.Id };
            var teamY = new Team { Name = "Blue Sharks", EventId = teamBuildingEvent.Id };
            context.Teams.AddRange(teamX, teamY);
            var game1 = new Game { Name = "Tug of War", MaxPoints = 100, EventId = teamBuildingEvent.Id };
            var game2 = new Game { Name = "Sack Race", MaxPoints = 50, EventId = teamBuildingEvent.Id };
            context.Games.AddRange(game1, game2); await context.SaveChangesAsync();
            context.GameScores.AddRange(new GameScore { GameId = game1.Id, TeamId = teamX.Id, Score = 100 }, new GameScore { GameId = game1.Id, TeamId = teamY.Id, Score = 80 }, new GameScore { GameId = game2.Id, TeamId = teamX.Id, Score = 40 }, new GameScore { GameId = game2.Id, TeamId = teamY.Id, Score = 50 });

            await context.SaveChangesAsync();
        }
    }
}