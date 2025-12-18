using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace EventManagementSystem.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // 1. ENSURE DATABASE IS CREATED
            context.Database.EnsureCreated();

            // Avoid seeding if users already exist
            if (context.Users.Any()) return;

            // ==========================================
            // 2. CREATE ROLES & USERS
            // ==========================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var role in roleNames)
                if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

            var users = new Dictionary<string, AppUser>();

            // Helper to create users
            async Task CreateUser(string key, string name, string role)
            {
                var user = new AppUser { UserName = $"{key}@ems.com", Email = $"{key}@ems.com", FullName = name, EmailConfirmed = true, PhoneNumber = "0901234567" };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users[key] = user;
            }

            // Create 1 Admin, 1 Manager, 3 Staffs, 2 Users
            await CreateUser("admin", "System Administrator", "Admin");
            await CreateUser("manager", "Alex Manager", "EventManager");
            await CreateUser("staff1", "Sarah Logistics", "Staff");
            await CreateUser("staff2", "Mike Technical", "Staff");
            await CreateUser("staff3", "Emily Media", "Staff");
            await CreateUser("user1", "John Doe (Participant)", "User");
            await CreateUser("user2", "Jane Smith (Participant)", "User");

            await context.SaveChangesAsync();

            // ==========================================
            // 3. MASTER DATA (ROOMS & EQUIPMENTS)
            // ==========================================
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Capacity = 500, Location = "Building A, Floor 5", Description = "Luxury venue with chandelier and surround sound." },
                new Room { Name = "Innovation Lab", Capacity = 50, Location = "Tech Hub, Room 101", Description = "High-tech room with smart boards." },
                new Room { Name = "City Stadium", Capacity = 5000, Location = "Sports Complex", Description = "Outdoor field with covered stands." },
                new Room { Name = "Exhibition Center", Capacity = 1000, Location = "Convention Hall", Description = "Open space for booths." }
            };
            context.Rooms.AddRange(rooms);

            // Create Equipments & Units
            var eqMic = new Equipment { Name = "Shure Wireless Mic", Brand = "Shure", Category = EquipmentCategory.Audio, ImageUrl = "https://images.unsplash.com/photo-1574169208507-84376144848b" };
            var eqCam = new Equipment { Name = "Sony Alpha Camera", Brand = "Sony", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1516035069371-29a1b244cc32" };
            var eqProjector = new Equipment { Name = "Epson 4K Projector", Brand = "Epson", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1535016120720-40c6874c3b1c" };

            context.Equipments.AddRange(eqMic, eqCam, eqProjector);
            await context.SaveChangesAsync();

            // Auto-generate Units
            void GenUnits(Equipment eq, int qty, string prefix)
            {
                for (int i = 1; i <= qty; i++) context.EquipmentUnits.Add(new EquipmentUnit { EquipmentId = eq.Id, UnitCode = $"{prefix}-{i:000}", Status = UnitStatus.Available });
            }
            GenUnits(eqMic, 15, "MIC");
            GenUnits(eqCam, 5, "CAM");
            GenUnits(eqProjector, 5, "PROJ");
            await context.SaveChangesAsync();

            // ==========================================
            // 4. GENERATE 12 MONTHLY EVENTS (2025)
            // ==========================================
            var random = new Random();
            int currentYear = DateTime.Now.Year; // Assuming we run this in 2025, or use 2025 fixed

            for (int month = 1; month <= 12; month++)
            {
                // Determine Date (15th of each month)
                var evtDate = new DateTime(currentYear, month, 15, 9, 0, 0);
                bool isPast = evtDate < DateTime.Now;

                // Define Event Details based on Month
                string evtName = "";
                EventType evtType = EventType.Workshop;
                string evtImg = "";
                int roomId = rooms[0].Id;
                string desc = "";

                switch (month)
                {
                    case 1:
                        evtName = "Global FinTech Summit 2025";
                        evtType = EventType.Workshop;
                        evtImg = "https://images.unsplash.com/photo-1540575467063-178a50c2df87";
                        desc = "Kickstarting the year with the biggest financial technology trends.";
                        roomId = rooms[0].Id; // Ballroom
                        break;
                    case 2:
                        evtName = "Spring Code Hackathon";
                        evtType = EventType.TeamBuilding;
                        evtImg = "https://images.unsplash.com/photo-1504384308090-c54be385263d";
                        desc = "48-hour coding marathon for developers.";
                        roomId = rooms[1].Id; // Lab
                        break;
                    case 3:
                        evtName = "Auto & Tech Expo";
                        evtType = EventType.Exhibition;
                        evtImg = "https://images.unsplash.com/photo-1531058020387-3be344556be6";
                        desc = "Showcasing the latest electric vehicles and AI tech.";
                        roomId = rooms[3].Id; // Exhibition Center
                        break;
                    case 4:
                        evtName = "City Marathon 2025";
                        evtType = EventType.Sport;
                        evtImg = "https://images.unsplash.com/photo-1552674605-469455302436";
                        desc = "Annual city run for charity.";
                        roomId = rooms[2].Id; // Stadium
                        break;
                    case 5:
                        evtName = "Visit: Tesla Gigafactory";
                        evtType = EventType.IndustrialVisit;
                        evtImg = "https://images.unsplash.com/photo-1565514020176-db70448a3cb3";
                        desc = "Exclusive tour of the manufacturing line.";
                        roomId = rooms[1].Id; // Meeting point
                        break;
                    case 6:
                        evtName = "Summer Leadership Retreat";
                        evtType = EventType.Workshop;
                        evtImg = "https://images.unsplash.com/photo-1517457373958-b7bdd4587205";
                        desc = "Leadership training for senior managers.";
                        roomId = rooms[0].Id;
                        break;
                    case 7:
                        evtName = "AI & Robotics Showcase";
                        evtType = EventType.Exhibition;
                        evtImg = "https://images.unsplash.com/photo-1485827404703-89f5520c7da0";
                        desc = "The future of robotics in one place.";
                        roomId = rooms[3].Id;
                        break;
                    case 8:
                        evtName = "Company Olympics";
                        evtType = EventType.Sport;
                        evtImg = "https://images.unsplash.com/photo-1526676037777-05a232554f77";
                        desc = "Internal sports competition for staff.";
                        roomId = rooms[2].Id;
                        break;
                    case 9:
                        evtName = "Visit: Amazon Fulfillment Center";
                        evtType = EventType.IndustrialVisit;
                        evtImg = "https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d";
                        desc = "Learn about world-class logistics.";
                        roomId = rooms[1].Id;
                        break;
                    case 10:
                        evtName = "Cybersecurity Conference";
                        evtType = EventType.Workshop;
                        evtImg = "https://images.unsplash.com/photo-1550751827-4bd374c3f58b";
                        desc = "Protecting your digital assets in 2025.";
                        roomId = rooms[0].Id;
                        break;
                    case 11:
                        evtName = "Creative Design Workshop";
                        evtType = EventType.TeamBuilding;
                        evtImg = "https://images.unsplash.com/photo-1531403009284-440f080d1e12";
                        desc = "Unlock your team's creativity.";
                        roomId = rooms[1].Id;
                        break;
                    case 12:
                        evtName = "Year-End Gala Dinner";
                        evtType = EventType.Workshop; // Or Party
                        evtImg = "https://images.unsplash.com/photo-1519671482502-9759101d4574";
                        desc = "Celebrating our achievements.";
                        roomId = rooms[0].Id;
                        break;
                }

                // --- CREATE EVENT ---
                var evt = new Event
                {
                    Name = evtName,
                    Description = desc,
                    Type = evtType,
                    StartDate = evtDate,
                    EndDate = evtDate.AddHours(5),
                    RoomId = roomId,
                    ImageUrl = evtImg,
                    CreatorId = users["manager"].Id,
                    IsActive = true,
                    TicketPrice = isPast ? 0 : 500000, // Just a base
                    GrantAmount = random.Next(2, 6) * 10000000 // 20M - 60M
                };
                context.Events.Add(evt);
                await context.SaveChangesAsync();

                // --- ADD COMMON DATA FOR ALL EVENTS ---

                // 1. Staff Assignments
                context.StaffAssignments.AddRange(
                    new StaffAssignment { EventId = evt.Id, StaffId = users["staff1"].Id, Role = "Logistics" },
                    new StaffAssignment { EventId = evt.Id, StaffId = users["staff2"].Id, Role = "Media" }
                );

                // 2. Budgets (General)
                context.Budgets.Add(new Budget { EventId = evt.Id, ItemName = "Marketing Ads", Category = "Marketing", EstimatedCost = 10000000, ActualCost = 12000000, IsPaid = true });
                context.Budgets.Add(new Budget { EventId = evt.Id, ItemName = "Venue Decor", Category = "Logistics", EstimatedCost = 5000000, ActualCost = 4500000, IsPaid = isPast });

                // 3. Tasks
                context.Tasks.Add(new TaskItem { EventId = evt.Id, Title = "Design Banner", Phase = "PreEvent", Status = isPast ? "Done" : "Done", Deadline = evt.StartDate.AddDays(-5) });
                context.Tasks.Add(new TaskItem { EventId = evt.Id, Title = "Setup Audio", Phase = "PreEvent", Status = isPast ? "Done" : "Pending", Deadline = evt.StartDate.AddHours(-2) });

                // 4. Sponsors
                context.Sponsors.Add(new Sponsor { EventId = evt.Id, Name = "Tech Corp", Amount = 20000000, SponsorshipType = "Cash", IsReceived = isPast });

                // --- ADD SPECIFIC DATA BASED ON TYPE ---

                if (evt.Type == EventType.Workshop)
                {
                    // Ticket Types
                    var t1 = new TicketType { EventId = evt.Id, Name = "VIP", Price = 1000000, Quantity = 50, SoldCount = isPast ? 50 : 5 };
                    var t2 = new TicketType { EventId = evt.Id, Name = "Standard", Price = 500000, Quantity = 200, SoldCount = isPast ? 150 : 20 };
                    context.TicketTypes.AddRange(t1, t2);

                    // Expenses
                    context.ExpenseSpeakers.Add(new ExpenseSpeaker { EventId = evt.Id, SpeakerName = "Dr. Alan Smith", Salary = 10000000, TravelCost = 2000000 });

                    // Agenda
                    context.EventSessions.Add(new EventSession { EventId = evt.Id, Title = "Keynote Speech", StartTime = evt.StartDate, EndTime = evt.StartDate.AddHours(1), Description = "Opening remarks." });
                }
                else if (evt.Type == EventType.Sport)
                {
                    // Teams & Matches
                    var tA = new Team { Name = "Red Lions", EventId = evt.Id };
                    var tB = new Team { Name = "Blue Sharks", EventId = evt.Id };
                    context.Teams.AddRange(tA, tB);
                    await context.SaveChangesAsync();

                    context.Matches.Add(new Match { EventId = evt.Id, TeamAId = tA.Id, TeamBId = tB.Id, StartTime = evt.StartDate, RoundName = "Final", Status = isPast ? "Finished" : "Scheduled", ScoreA = isPast ? 3 : 0, ScoreB = isPast ? 1 : 0 });

                    // Awards
                    context.ExpenseAwards.Add(new ExpenseAward { EventId = evt.Id, AwardName = "Gold Cup", UnitPrice = 5000000 });
                }
                else if (evt.Type == EventType.Exhibition)
                {
                    // Exhibitors & Booths
                    var ex1 = new Exhibitor { CompanyName = "Samsung", LogoUrl = "https://upload.wikimedia.org/wikipedia/commons/2/24/Samsung_Logo.svg" };
                    context.Exhibitors.Add(ex1);
                    await context.SaveChangesAsync();

                    context.Booths.Add(new Booth { EventId = evt.Id, Name = "A1", Category = "VIP", Price = 20000000, Status = "Booked", ExhibitorId = ex1.Id });
                    context.Booths.Add(new Booth { EventId = evt.Id, Name = "A2", Category = "Standard", Price = 10000000, Status = "Available" });

                    // Expenses
                    context.ExpenseSetups.Add(new ExpenseSetup { EventId = evt.Id, ItemName = "Booth Construction", Cost = 50000000 });
                }
                else if (evt.Type == EventType.IndustrialVisit)
                {
                    // Logistics
                    var bus = new Vehicle { EventId = evt.Id, Name = "Bus 01", Capacity = 45, PlateNumber = "59B-12345" };
                    context.Vehicles.Add(bus);

                    context.ExpenseLogistics.Add(new ExpenseLogistic { EventId = evt.Id, ItemName = "Bus Rental", Cost = 8000000, Vendor = "Travel Co." });

                    // Itinerary
                    context.EventSessions.Add(new EventSession { EventId = evt.Id, Title = "Departure", StartTime = evt.StartDate, Description = "Gather at Lobby." });
                }

                // 5. REGISTRATIONS & FEEDBACK (Only for Past/Current)
                if (isPast)
                {
                    // User 1 checked in & feedback
                    context.Registrations.Add(new Registration { EventId = evt.Id, UserId = users["user1"].Id, Status = "CheckedIn", RegisterDate = evt.StartDate.AddDays(-10), TicketCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper() });
                    context.Feedbacks.Add(new Feedback
                    {
                        EventId = evt.Id,
                        UserId = users["user1"].Id,
                        OverallRating = 5,
                        ContentRating = 4,
                        TimeRating = 5,
                        OrganizationRating = 5,
                        Comment = "Great event! Learned a lot.",
                        Sentiment = "Positive"
                    });

                    // User 2 confirmed but no show
                    context.Registrations.Add(new Registration { EventId = evt.Id, UserId = users["user2"].Id, Status = "Confirmed", RegisterDate = evt.StartDate.AddDays(-5), TicketCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper() });
                }
                else
                {
                    // Future events: Just registered
                    context.Registrations.Add(new Registration { EventId = evt.Id, UserId = users["user1"].Id, Status = "PendingPayment", RegisterDate = DateTime.Now, TicketCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper() });
                }

                await context.SaveChangesAsync();
            }
        }
    }
}