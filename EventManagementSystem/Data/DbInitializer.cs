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
            // 2. CREATE ROLES & USERS (Many users and staff)
            // ==========================================
            string[] roleNames = { "Admin", "EventManager", "Staff", "User" };
            foreach (var role in roleNames)
                if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

            var users = new Dictionary<string, AppUser>();

            // Helper to create users
            async Task CreateUser(string key, string name, string role, string phone = "0901234567")
            {
                var user = new AppUser
                {
                    UserName = $"{key}@ems.com",
                    Email = $"{key}@ems.com",
                    FullName = name,
                    EmailConfirmed = true,
                    PhoneNumber = phone
                };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users[key] = user;
            }

            // Create Admins
            await CreateUser("admin", "System Administrator", "Admin", "0900000001");
            await CreateUser("admin2", "Deputy Administrator", "Admin", "0900000002");

            // Create Event Managers
            await CreateUser("manager", "Alex Manager", "EventManager", "0901000001");
            await CreateUser("manager2", "Sarah Johnson", "EventManager", "0901000002");
            await CreateUser("manager3", "Michael Chen", "EventManager", "0901000003");

            // Create Staff (15 staff members)
            await CreateUser("staff1", "Sarah Logistics", "Staff", "0902000001");
            await CreateUser("staff2", "Mike Technical", "Staff", "0902000002");
            await CreateUser("staff3", "Emily Media", "Staff", "0902000003");
            await CreateUser("staff4", "David Security", "Staff", "0902000004");
            await CreateUser("staff5", "Lisa Reception", "Staff", "0902000005");
            await CreateUser("staff6", "Tom Audio", "Staff", "0902000006");
            await CreateUser("staff7", "Anna Catering", "Staff", "0902000007");
            await CreateUser("staff8", "John Setup", "Staff", "0902000008");
            await CreateUser("staff9", "Maria Photography", "Staff", "0902000009");
            await CreateUser("staff10", "James Coordination", "Staff", "0902000010");
            await CreateUser("staff11", "Emma Marketing", "Staff", "0902000011");
            await CreateUser("staff12", "Robert IT", "Staff", "0902000012");
            await CreateUser("staff13", "Sophia Hospitality", "Staff", "0902000013");
            await CreateUser("staff14", "Daniel Transport", "Staff", "0902000014");
            await CreateUser("staff15", "Olivia Finance", "Staff", "0902000015");

            // Create Regular Users (15 users)
            await CreateUser("user1", "John Doe", "User", "0903000001");
            await CreateUser("user2", "Jane Smith", "User", "0903000002");
            await CreateUser("user3", "Robert Brown", "User", "0903000003");
            await CreateUser("user4", "Emily Davis", "User", "0903000004");
            await CreateUser("user5", "Michael Wilson", "User", "0903000005");
            await CreateUser("user6", "Jessica Martinez", "User", "0903000006");
            await CreateUser("user7", "William Anderson", "User", "0903000007");
            await CreateUser("user8", "Ashley Taylor", "User", "0903000008");
            await CreateUser("user9", "David Thomas", "User", "0903000009");
            await CreateUser("user10", "Amanda Jackson", "User", "0903000010");
            await CreateUser("user11", "Christopher White", "User", "0903000011");
            await CreateUser("user12", "Michelle Harris", "User", "0903000012");
            await CreateUser("user13", "Matthew Martin", "User", "0903000013");
            await CreateUser("user14", "Laura Thompson", "User", "0903000014");
            await CreateUser("user15", "Daniel Garcia", "User", "0903000015");

            await context.SaveChangesAsync();

            // ==========================================
            // 3. MASTER DATA (ROOMS & EQUIPMENTS)
            // ==========================================
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Capacity = 500, Location = "Building A, Floor 5", Description = "Luxury venue with chandelier and surround sound.", IsStructured = true },
                new Room { Name = "Innovation Lab", Capacity = 50, Location = "Tech Hub, Room 101", Description = "High-tech room with smart boards.", IsStructured = true },
                new Room { Name = "City Stadium", Capacity = 5000, Location = "Sports Complex", Description = "Outdoor field with covered stands.", IsStructured = true },
                new Room { Name = "Exhibition Center", Capacity = 1000, Location = "Convention Hall", Description = "Open space for booths.", IsStructured = false },
                new Room { Name = "Conference Hall A", Capacity = 300, Location = "Building B, Floor 3", Description = "Modern conference facility.", IsStructured = true },
                new Room { Name = "Auditorium", Capacity = 800, Location = "Main Building, Floor 1", Description = "Large auditorium with stage.", IsStructured = true },
                new Room { Name = "Training Room", Capacity = 100, Location = "Building C, Floor 2", Description = "Training and workshop space.", IsStructured = true },
                new Room { Name = "Outdoor Plaza", Capacity = 2000, Location = "Central Plaza", Description = "Open-air event space.", IsStructured = false }
            };
            context.Rooms.AddRange(rooms);
            await context.SaveChangesAsync();

            // Create Room Layouts (Sections and Seats) for structured rooms
            var structuredRooms = rooms.Where(r => r.IsStructured).ToList();
            foreach (var room in structuredRooms)
            {
                // Create sections based on room capacity
                var sections = new List<Section>();
                int totalCapacity = 0;

                if (room.Capacity >= 1000)
                {
                    // Large venue: VIP, Premium, Standard sections
                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "VIP Section",
                        Type = SectionType.Seated,
                        RowCount = 5,
                        ColCount = 10,
                        Capacity = 50,
                        BasePrice = 2000000,
                        X = 100,
                        Y = 50,
                        Width = 200,
                        Height = 150,
                        ColorCode = "#FFD700"
                    });
                    totalCapacity += 50;

                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "Premium Section",
                        Type = SectionType.Seated,
                        RowCount = 10,
                        ColCount = 15,
                        Capacity = 150,
                        BasePrice = 1000000,
                        X = 100,
                        Y = 220,
                        Width = 300,
                        Height = 200,
                        ColorCode = "#4169E1"
                    });
                    totalCapacity += 150;

                    int remaining = room.Capacity - totalCapacity;
                    int rows = (int)Math.Ceiling(remaining / 20.0);
                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "Standard Section",
                        Type = SectionType.Seated,
                        RowCount = rows,
                        ColCount = 20,
                        Capacity = remaining,
                        BasePrice = 500000,
                        X = 100,
                        Y = 440,
                        Width = 400,
                        Height = rows * 30,
                        ColorCode = "#32CD32"
                    });
                }
                else if (room.Capacity >= 300)
                {
                    // Medium venue: Premium and Standard
                    int premium = room.Capacity / 3;
                    int standard = room.Capacity - premium;

                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "Premium Section",
                        Type = SectionType.Seated,
                        RowCount = 8,
                        ColCount = (int)Math.Ceiling(premium / 8.0),
                        Capacity = premium,
                        BasePrice = 800000,
                        X = 100,
                        Y = 100,
                        Width = 250,
                        Height = 200,
                        ColorCode = "#4169E1"
                    });

                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "Standard Section",
                        Type = SectionType.Seated,
                        RowCount = 10,
                        ColCount = (int)Math.Ceiling(standard / 10.0),
                        Capacity = standard,
                        BasePrice = 400000,
                        X = 100,
                        Y = 320,
                        Width = 300,
                        Height = 250,
                        ColorCode = "#32CD32"
                    });
                }
                else
                {
                    // Small venue: Single section
                    int rows = (int)Math.Ceiling(Math.Sqrt(room.Capacity));
                    int cols = (int)Math.Ceiling(room.Capacity / (double)rows);
                    sections.Add(new Section
                    {
                        RoomId = room.Id,
                        Name = "Main Section",
                        Type = SectionType.Seated,
                        RowCount = rows,
                        ColCount = cols,
                        Capacity = room.Capacity,
                        BasePrice = 300000,
                        X = 100,
                        Y = 100,
                        Width = cols * 25,
                        Height = rows * 30,
                        ColorCode = "#4f46e5"
                    });
                }

                context.Sections.AddRange(sections);
                await context.SaveChangesAsync();

                // Create Seats for each section
                foreach (var section in sections)
                {
                    var seats = new List<Seat>();
                    for (int row = 0; row < section.RowCount; row++)
                    {
                        for (int col = 0; col < section.ColCount && seats.Count < section.Capacity; col++)
                        {
                            seats.Add(new Seat
                            {
                                SectionId = section.Id,
                                Name = $"{section.Name.Substring(0, 1)}-{row + 1:D2}-{col + 1:D2}",
                                RowIndex = row,
                                ColIndex = col
                            });
                        }
                    }
                    context.Seats.AddRange(seats);
                }
            }

            // Create Equipments & Units
            var eqMic = new Equipment { Name = "Shure Wireless Mic", Brand = "Shure", Category = EquipmentCategory.Audio, ImageUrl = "https://images.unsplash.com/photo-1574169208507-84376144848b" };
            var eqCam = new Equipment { Name = "Sony Alpha Camera", Brand = "Sony", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1516035069371-29a1b244cc32" };
            var eqProjector = new Equipment { Name = "Epson 4K Projector", Brand = "Epson", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1535016120720-40c6874c3b1c" };
            var eqSpeaker = new Equipment { Name = "JBL Professional Speaker", Brand = "JBL", Category = EquipmentCategory.Audio, ImageUrl = "https://images.unsplash.com/photo-1608043152269-423dbba4e7e1" };
            var eqLight = new Equipment { Name = "LED Stage Light", Brand = "Chauvet", Category = EquipmentCategory.Lighting, ImageUrl = "https://images.unsplash.com/photo-1514525253161-7a46d19cd819" };
            var eqScreen = new Equipment { Name = "Projection Screen 300\"", Brand = "Elite Screens", Category = EquipmentCategory.Visual, ImageUrl = "https://images.unsplash.com/photo-1551650975-87deedd944c3" };

            context.Equipments.AddRange(eqMic, eqCam, eqProjector, eqSpeaker, eqLight, eqScreen);
            await context.SaveChangesAsync();

            // Auto-generate Units
            void GenUnits(Equipment eq, int qty, string prefix)
            {
                for (int i = 1; i <= qty; i++)
                    context.EquipmentUnits.Add(new EquipmentUnit { EquipmentId = eq.Id, UnitCode = $"{prefix}-{i:000}", Status = UnitStatus.Available });
            }
            GenUnits(eqMic, 20, "MIC");
            GenUnits(eqCam, 10, "CAM");
            GenUnits(eqProjector, 8, "PROJ");
            GenUnits(eqSpeaker, 12, "SPK");
            GenUnits(eqLight, 15, "LIGHT");
            GenUnits(eqScreen, 6, "SCRN");
            await context.SaveChangesAsync();

            // ==========================================
            // 4. GENERATE EVENTS FOR 2025 (2-3 per month, evenly distributed)
            // ==========================================
            var random = new Random(42); // Fixed seed for reproducibility
            int year2025 = 2025;
            var eventTypes = Enum.GetValues<EventType>().ToList();
            int typeIndex = 0;

            // Event names pool for each type
            var eventNames = new Dictionary<EventType, List<string>>
            {
                [EventType.Workshop] = new List<string>
                {
                    "Global FinTech Summit", "AI & Machine Learning Conference", "Cybersecurity Workshop",
                    "Digital Marketing Masterclass", "Leadership Development Program", "Data Science Bootcamp",
                    "Cloud Computing Seminar", "Blockchain Technology Forum", "UX/UI Design Workshop",
                    "Project Management Certification", "Agile Methodology Training", "Business Analytics Summit"
                },
                [EventType.Exhibition] = new List<string>
                {
                    "Auto & Tech Expo", "AI & Robotics Showcase", "Green Energy Exhibition",
                    "Fashion & Design Fair", "Food & Beverage Expo", "Smart Home Technology Show",
                    "Healthcare Innovation Expo", "Education Technology Fair", "Real Estate Expo",
                    "Art & Culture Exhibition", "Gaming & Entertainment Expo", "Sustainable Living Fair"
                },
                [EventType.Sport] = new List<string>
                {
                    "City Marathon", "Company Olympics", "Basketball Championship",
                    "Football Tournament", "Swimming Competition", "Cycling Race",
                    "Tennis Championship", "Volleyball League", "Badminton Tournament",
                    "Table Tennis Championship", "Athletics Meet", "Triathlon Challenge"
                },
                [EventType.TeamBuilding] = new List<string>
                {
                    "Spring Code Hackathon", "Creative Design Workshop", "Team Adventure Challenge",
                    "Innovation Sprint", "Leadership Retreat", "Communication Skills Training",
                    "Problem Solving Workshop", "Team Collaboration Day", "Strategic Planning Session",
                    "Team Bonding Camp", "Creative Thinking Workshop", "Team Excellence Program"
                },
                [EventType.IndustrialVisit] = new List<string>
                {
                    "Visit: Tesla Gigafactory", "Visit: Amazon Fulfillment Center", "Visit: Google Campus",
                    "Visit: Microsoft Innovation Center", "Visit: Samsung Manufacturing", "Visit: Apple Park",
                    "Visit: Intel Chip Factory", "Visit: Boeing Assembly Plant", "Visit: Toyota Production Line",
                    "Visit: Coca-Cola Factory", "Visit: Nestle Plant", "Visit: Unilever Factory"
                }
            };

            var eventDescriptions = new Dictionary<EventType, List<string>>
            {
                [EventType.Workshop] = new List<string>
                {
                    "Join industry leaders for cutting-edge insights and hands-on learning.",
                    "Comprehensive training program with expert instructors and practical exercises.",
                    "Network with professionals and gain valuable skills for your career."
                },
                [EventType.Exhibition] = new List<string>
                {
                    "Discover the latest innovations and products from leading companies.",
                    "Explore interactive displays and meet industry experts.",
                    "Experience the future of technology and design in one place."
                },
                [EventType.Sport] = new List<string>
                {
                    "Compete in exciting matches and showcase your athletic skills.",
                    "Join teams and participate in thrilling sports competitions.",
                    "Experience the thrill of competitive sports and team spirit."
                },
                [EventType.TeamBuilding] = new List<string>
                {
                    "Build stronger teams through collaborative activities and challenges.",
                    "Enhance communication and teamwork skills in a fun environment.",
                    "Foster innovation and creativity through interactive workshops."
                },
                [EventType.IndustrialVisit] = new List<string>
                {
                    "Exclusive behind-the-scenes tour of world-class manufacturing facilities.",
                    "Learn about cutting-edge production processes and technologies.",
                    "Gain insights into industry best practices and innovation."
                }
            };

            var eventImages = new Dictionary<EventType, List<string>>
            {
                [EventType.Workshop] = new List<string>
                {
                    "https://images.unsplash.com/photo-1540575467063-178a50c2df87",
                    "https://images.unsplash.com/photo-1550751827-4bd374c3f58b",
                    "https://images.unsplash.com/photo-1517457373958-b7bdd4587205"
                },
                [EventType.Exhibition] = new List<string>
                {
                    "https://images.unsplash.com/photo-1531058020387-3be344556be6",
                    "https://images.unsplash.com/photo-1485827404703-89f5520c7da0",
                    "https://images.unsplash.com/photo-1552664730-d307ca884978"
                },
                [EventType.Sport] = new List<string>
                {
                    "https://images.unsplash.com/photo-1552674605-469455302436",
                    "https://images.unsplash.com/photo-1526676037777-05a232554f77",
                    "https://images.unsplash.com/photo-1571019613454-1cb2f99b2d8b"
                },
                [EventType.TeamBuilding] = new List<string>
                {
                    "https://images.unsplash.com/photo-1504384308090-c54be385263d",
                    "https://images.unsplash.com/photo-1531403009284-440f080d1e12",
                    "https://images.unsplash.com/photo-1522202176988-66273c2fd55f"
                },
                [EventType.IndustrialVisit] = new List<string>
                {
                    "https://images.unsplash.com/photo-1565514020176-db70448a3cb3",
                    "https://images.unsplash.com/photo-1586528116311-ad8dd3c8310d",
                    "https://images.unsplash.com/photo-1581092160562-40aa08e78837"
                }
            };

            // Generate events for each month in 2025
            for (int month = 1; month <= 12; month++)
            {
                int eventsThisMonth = random.Next(2, 4); // 2-3 events per month

                for (int e = 0; e < eventsThisMonth; e++)
                {
                    // Distribute event types evenly
                    EventType evtType = eventTypes[typeIndex % eventTypes.Count];
                    typeIndex++;

                    // Determine Date (spread throughout the month)
                    int day = random.Next(5, 26); // Between 5th and 25th
                    int hour = random.Next(8, 18); // Between 8 AM and 6 PM
                    var evtDate = new DateTime(year2025, month, day, hour, 0, 0);
                    bool isPast = evtDate < DateTime.Now;

                    // Select event details
                    var names = eventNames[evtType];
                    var descriptions = eventDescriptions[evtType];
                    var images = eventImages[evtType];

                    string evtName = $"{names[random.Next(names.Count)]} {year2025}";
                    string desc = descriptions[random.Next(descriptions.Count)];
                    string evtImg = images[random.Next(images.Count)];

                    // Select appropriate room based on event type
                    Room selectedRoom;
                    if (evtType == EventType.Sport)
                        selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Stadium")) ?? rooms[2];
                    else if (evtType == EventType.Exhibition)
                        selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Exhibition")) ?? rooms[3];
                    else if (evtType == EventType.IndustrialVisit)
                        selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Lab") || r.Name.Contains("Training")) ?? rooms[1];
                    else
                        selectedRoom = rooms[random.Next(rooms.Count)];

                    // Create Event
                    var evt = new Event
                    {
                        Name = evtName,
                        Description = desc,
                        Type = evtType,
                        StartDate = evtDate,
                        EndDate = evtDate.AddHours(random.Next(3, 8)),
                        RoomId = selectedRoom.Id,
                        ImageUrl = evtImg,
                        CreatorId = users["manager"].Id,
                        IsActive = true,
                        TicketPrice = random.Next(200000, 2000000),
                        EstimatedBudget = random.Next(50, 200) * 1000000,
                        GrantAmount = random.Next(10, 50) * 1000000,
                        SafetyRules = evtType == EventType.IndustrialVisit
                            ? "Please wear long pants, closed-toe shoes, and follow workplace safety regulations."
                            : null
                    };
                    context.Events.Add(evt);
                    await context.SaveChangesAsync();

                    // Fill all event data
                    await FillEventData(context, evt, users, rooms, random, isPast, selectedRoom);
                }
            }

            // ==========================================
            // 5. GENERATE 10 EVENTS FOR Q1 2026
            // ==========================================
            int year2026 = 2026;
            for (int i = 0; i < 10; i++)
            {
                int month = random.Next(1, 4); // Jan, Feb, or Mar
                int day = random.Next(5, 26);
                int hour = random.Next(8, 18);
                var evtDate = new DateTime(year2026, month, day, hour, 0, 0);

                EventType evtType = eventTypes[typeIndex % eventTypes.Count];
                typeIndex++;

                var names = eventNames[evtType];
                var descriptions = eventDescriptions[evtType];
                var images = eventImages[evtType];

                string evtName = $"{names[random.Next(names.Count)]} {year2026}";
                string desc = descriptions[random.Next(descriptions.Count)];
                string evtImg = images[random.Next(images.Count)];

                Room selectedRoom;
                if (evtType == EventType.Sport)
                    selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Stadium")) ?? rooms[2];
                else if (evtType == EventType.Exhibition)
                    selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Exhibition")) ?? rooms[3];
                else if (evtType == EventType.IndustrialVisit)
                    selectedRoom = rooms.FirstOrDefault(r => r.Name.Contains("Lab") || r.Name.Contains("Training")) ?? rooms[1];
                else
                    selectedRoom = rooms[random.Next(rooms.Count)];

                var evt = new Event
                {
                    Name = evtName,
                    Description = desc,
                    Type = evtType,
                    StartDate = evtDate,
                    EndDate = evtDate.AddHours(random.Next(3, 8)),
                    RoomId = selectedRoom.Id,
                    ImageUrl = evtImg,
                    CreatorId = users["manager"].Id,
                    IsActive = true,
                    TicketPrice = random.Next(200000, 2000000),
                    EstimatedBudget = random.Next(50, 200) * 1000000,
                    GrantAmount = random.Next(10, 50) * 1000000,
                    SafetyRules = evtType == EventType.IndustrialVisit
                        ? "Please wear long pants, closed-toe shoes, and follow workplace safety regulations."
                        : null
                };
                context.Events.Add(evt);
                await context.SaveChangesAsync();

                await FillEventData(context, evt, users, rooms, random, false, selectedRoom);
            }

            await context.SaveChangesAsync();
        }

        private static async Task FillEventData(
            ApplicationDbContext context,
            Event evt,
            Dictionary<string, AppUser> users,
            List<Room> rooms,
            Random random,
            bool isPast,
            Room selectedRoom)
        {
            // 1. STAFF ASSIGNMENTS (3-5 staff per event)
            var staffKeys = users.Keys.Where(k => k.StartsWith("staff")).ToList();
            var assignedStaff = staffKeys.OrderBy(x => random.Next()).Take(random.Next(3, 6)).ToList();

            var roles = new[] { "Logistics", "Media", "Security", "Reception", "Technical", "Catering", "Photography", "Coordination" };
            foreach (var staffKey in assignedStaff)
            {
                context.StaffAssignments.Add(new StaffAssignment
                {
                    EventId = evt.Id,
                    StaffId = users[staffKey].Id,
                    Role = roles[random.Next(roles.Length)],
                    AssignedDate = evt.StartDate.AddDays(-random.Next(7, 30))
                });
            }

            // 2. BUDGETS (5-8 budget items)
            var budgetCategories = new[] { "Marketing", "Logistics", "F&B", "Staff", "Equipment", "Venue", "Production", "Other" };
            var budgetItems = new[]
            {
                ("Marketing Ads", "Marketing", 10000000, 12000000),
                ("Venue Rental", "Venue", 15000000, 15000000),
                ("Catering Services", "F&B", 8000000, 7500000),
                ("Staff Wages", "Staff", 5000000, 5000000),
                ("Equipment Rental", "Equipment", 6000000, 5800000),
                ("Decorations", "Production", 4000000, 4200000),
                ("Transportation", "Logistics", 3000000, 3200000),
                ("Printing Materials", "Marketing", 2000000, 2100000)
            };

            var selectedBudgets = budgetItems.OrderBy(x => random.Next()).Take(random.Next(5, 9)).ToList();
            foreach (var (itemName, category, estCost, actCost) in selectedBudgets)
            {
                context.Budgets.Add(new Budget
                {
                    EventId = evt.Id,
                    ItemName = itemName,
                    Category = category,
                    EstimatedCost = estCost,
                    ActualCost = isPast ? actCost : estCost,
                    IsPaid = isPast && random.Next(100) > 20 // 80% paid if past
                });
            }

            // 3. TASKS (5-8 tasks)
            var taskTitles = new[]
            {
                ("Design Banner", "PreEvent", evt.StartDate.AddDays(-10)),
                ("Setup Audio", "PreEvent", evt.StartDate.AddHours(-2)),
                ("Prepare Catering", "PreEvent", evt.StartDate.AddDays(-1)),
                ("Coordinate Staff", "PreEvent", evt.StartDate.AddDays(-3)),
                ("Test Equipment", "PreEvent", evt.StartDate.AddHours(-4)),
                ("Welcome Guests", "DuringEvent", evt.StartDate),
                ("Monitor Event", "DuringEvent", evt.StartDate.AddHours(2)),
                ("Cleanup", "PostEvent", evt.EndDate.AddHours(1)),
                ("Collect Feedback", "PostEvent", evt.EndDate.AddDays(1)),
                ("Generate Report", "PostEvent", evt.EndDate.AddDays(2))
            };

            var selectedTasks = taskTitles.OrderBy(x => random.Next()).Take(random.Next(5, 9)).ToList();
            foreach (var (title, phase, deadline) in selectedTasks)
            {
                string status = isPast && deadline < DateTime.Now ? (random.Next(100) > 10 ? "Done" : "InProgress") : "Pending";
                context.Tasks.Add(new TaskItem
                {
                    EventId = evt.Id,
                    Title = title,
                    Phase = phase,
                    Status = status,
                    Deadline = deadline,
                    CompletedAt = isPast && status == "Done" ? deadline.AddHours(random.Next(1, 5)) : null
                });
            }

            // 4. SPONSORS (2-4 sponsors per event)
            var sponsorNames = new[]
            {
                ("Tech Corp", "techcorp@email.com", "Cash", 20000000),
                ("Global Industries", "contact@global.com", "Cash", 15000000),
                ("Innovation Partners", "info@innovation.com", "In-Kind", 10000000),
                ("Premium Solutions", "sales@premium.com", "Cash", 25000000),
                ("Digital Ventures", "hello@digital.com", "In-Kind", 12000000),
                ("Future Systems", "contact@future.com", "Cash", 18000000)
            };

            var selectedSponsors = sponsorNames.OrderBy(x => random.Next()).Take(random.Next(2, 5)).ToList();
            foreach (var (name, contact, type, amount) in selectedSponsors)
            {
                context.Sponsors.Add(new Sponsor
                {
                    EventId = evt.Id,
                    Name = name,
                    ContactInfo = contact,
                    SponsorshipType = type,
                    Amount = amount,
                    IsReceived = isPast && random.Next(100) > 15, // 85% received if past
                    LogoUrl = $"https://logo.clearbit.com/{name.ToLower().Replace(" ", "")}.com"
                });
            }

            // 5. TICKET TYPES (3-5 ticket tiers)
            var sections = await context.Sections.Where(s => s.RoomId == selectedRoom.Id).ToListAsync();
            var userKeys = users.Keys.Where(k => k.StartsWith("user")).ToList();
            var ticketTypes = new List<TicketType>();

            if (sections.Any())
            {
                var ticketTiers = new[]
                {
                    ("VIP", 2000000, "Includes buffet, gifts, priority seating"),
                    ("Premium", 1200000, "Includes drinks, good seating"),
                    ("Standard", 600000, "Standard ticket"),
                    ("Student", 300000, "For students (student ID required)"),
                    ("Early Bird", 400000, "Early bird ticket (discount)")
                };

                int tierCount = random.Next(3, 6);
                var selectedTiers = ticketTiers.Take(tierCount).ToList();

                for (int i = 0; i < selectedTiers.Count && i < sections.Count; i++)
                {
                    var (tierName, price, desc) = selectedTiers[i];
                    var section = sections[i];
                    int quantity = section.Capacity;
                    
                    // Calculate desired sold count, but limit by available users
                    int desiredSoldCount = isPast ? random.Next((int)(quantity * 0.6), (int)(quantity * 0.95)) : random.Next(0, (int)(quantity * 0.3));
                    int actualSoldCount = Math.Min(desiredSoldCount, userKeys.Count);

                    var ticketType = new TicketType
                    {
                        EventId = evt.Id,
                        Name = tierName,
                        Price = price,
                        Quantity = quantity,
                        SoldCount = actualSoldCount,
                        Description = desc,
                        SectionId = section.Id
                    };
                    context.TicketTypes.Add(ticketType);
                    ticketTypes.Add(ticketType);
                }
            }
            else
            {
                // If no sections, create ticket types without section
                var ticketTiers = new[]
                {
                    ("VIP", 2000000, "Includes buffet, gifts"),
                    ("Standard", 600000, "Standard ticket"),
                    ("Student", 300000, "For students")
                };

                foreach (var (tierName, price, desc) in ticketTiers)
                {
                    int quantity = random.Next(100, 500);
                    
                    // Calculate desired sold count, but limit by available users
                    int desiredSoldCount = isPast ? random.Next((int)(quantity * 0.6), (int)(quantity * 0.95)) : random.Next(0, (int)(quantity * 0.3));
                    int actualSoldCount = Math.Min(desiredSoldCount, userKeys.Count);

                    var ticketType = new TicketType
                    {
                        EventId = evt.Id,
                        Name = tierName,
                        Price = price,
                        Quantity = quantity,
                        SoldCount = actualSoldCount,
                        Description = desc
                    };
                    context.TicketTypes.Add(ticketType);
                    ticketTypes.Add(ticketType);
                }
            }
            await context.SaveChangesAsync();

            // 6. REGISTRATIONS (Ticket purchases/sales) - Create actual registrations matching SoldCount
            if (ticketTypes.Any())
            {
                // Track which users have been used to avoid duplicates across ticket types
                var usedUserKeys = new HashSet<string>();

                foreach (var ticketType in ticketTypes)
                {
                    // Create registrations based on sold count
                    int registrationsToCreate = ticketType.SoldCount;
                    
                    // Get available users (not yet used for this event)
                    var availableUserKeys = userKeys.Where(k => !usedUserKeys.Contains(k)).ToList();
                    
                    // If we don't have enough users, reuse some (realistic scenario)
                    if (availableUserKeys.Count < registrationsToCreate)
                    {
                        availableUserKeys = userKeys.ToList(); // Allow reuse if needed
                    }
                    
                    var selectedUsers = availableUserKeys.OrderBy(x => random.Next()).Take(registrationsToCreate).ToList();
                    
                    // Mark selected users as used
                    foreach (var key in selectedUsers)
                    {
                        usedUserKeys.Add(key);
                    }

                    foreach (var userKey in selectedUsers)
                    {
                        string status = isPast
                            ? (random.Next(100) > 10 ? "CheckedIn" : "Confirmed")
                            : (random.Next(100) > 30 ? "Confirmed" : "PendingPayment");

                        var registration = new Registration
                        {
                            EventId = evt.Id,
                            UserId = users[userKey].Id,
                            TicketTypeId = ticketType.Id,
                            Status = status,
                            RegisterDate = evt.StartDate.AddDays(-random.Next(1, 30)),
                            TicketCode = Guid.NewGuid().ToString().Substring(0, 8).ToUpper()
                        };

                        // Assign seat if available
                        if (ticketType.SectionId.HasValue)
                        {
                            var availableSeats = await context.Seats
                                .Where(s => s.SectionId == ticketType.SectionId.Value)
                                .Where(s => !context.Registrations.Any(r => r.SeatId == s.Id && r.EventId == evt.Id))
                                .ToListAsync();

                            if (availableSeats.Any())
                            {
                                registration.SeatId = availableSeats[random.Next(availableSeats.Count)].Id;
                            }
                        }

                        context.Registrations.Add(registration);
                    }
                }
            }

            // 7. EVENT SESSIONS (2-5 sessions)
            var sessionTitles = new[]
            {
                ("Opening Ceremony", "Welcome and introduction"),
                ("Keynote Speech", "Main presentation"),
                ("Panel Discussion", "Expert panel Q&A"),
                ("Workshop Session", "Hands-on learning"),
                ("Networking Break", "Coffee and networking"),
                ("Closing Remarks", "Summary and thanks")
            };

            int sessionCount = random.Next(2, 6);
            var selectedSessions = sessionTitles.Take(sessionCount).ToList();
            DateTime currentTime = evt.StartDate;

            foreach (var (title, desc) in selectedSessions)
            {
                var session = new EventSession
                {
                    EventId = evt.Id,
                    Title = title,
                    Description = desc,
                    StartTime = currentTime,
                    EndTime = currentTime.AddHours(random.Next(1, 3)),
                    Location = selectedRoom.Name
                };
                context.EventSessions.Add(session);
                currentTime = session.EndTime.AddMinutes(15); // 15 min break
            }

            // 8. EQUIPMENT ASSIGNMENTS (2-4 equipment types)
            var equipments = await context.Equipments.ToListAsync();
            var selectedEquipments = equipments.OrderBy(x => random.Next()).Take(random.Next(2, 5)).ToList();

            foreach (var equipment in selectedEquipments)
            {
                context.EventEquipments.Add(new EventEquipment
                {
                    EventId = evt.Id,
                    EquipmentId = equipment.Id,
                    QuantityUsed = random.Next(1, 5)
                });
            }

            // 9. FEEDBACKS (Only for past events)
            if (isPast)
            {
                var registrations = await context.Registrations
                    .Where(r => r.EventId == evt.Id && r.Status == "CheckedIn")
                    .Take(random.Next(5, 15))
                    .ToListAsync();

                foreach (var reg in registrations)
                {
                    if (random.Next(100) > 40) // 60% feedback rate
                    {
                        var ratings = new[] { 3, 4, 5 };
                        context.Feedbacks.Add(new Feedback
                        {
                            EventId = evt.Id,
                            UserId = reg.UserId,
                            OverallRating = ratings[random.Next(ratings.Length)],
                            ContentRating = ratings[random.Next(ratings.Length)],
                            TimeRating = ratings[random.Next(ratings.Length)],
                            OrganizationRating = ratings[random.Next(ratings.Length)],
                            Comment = new[] { "Great event!", "Very informative.", "Enjoyed it a lot.", "Could be better.", "Excellent organization." }[random.Next(5)],
                            Sentiment = random.Next(100) > 20 ? "Positive" : "Neutral",
                            SubmittedAt = evt.EndDate.AddHours(random.Next(1, 48))
                        });
                    }
                }
            }

            // 10. TYPE-SPECIFIC DATA
            if (evt.Type == EventType.Workshop)
            {
                // Speakers
                var speakerNames = new[]
                {
                    ("Dr. Alan Smith", "CEO", "Tech Corp"),
                    ("Prof. Sarah Johnson", "Professor", "University"),
                    ("Mr. Michael Chen", "Senior Director", "Innovation Labs"),
                    ("Dr. Emily Davis", "Chief Scientist", "Research Institute")
                };

                var selectedSpeakers = speakerNames.OrderBy(x => random.Next()).Take(random.Next(2, 4)).ToList();
                foreach (var (name, title, company) in selectedSpeakers)
                {
                    var speaker = new Speaker
                    {
                        Name = name,
                        JobTitle = title,
                        Company = company,
                        Bio = $"Expert in the field with over 15 years of experience.",
                        Email = $"{name.ToLower().Replace(" ", ".")}@email.com"
                    };
                    context.Speakers.Add(speaker);
                    await context.SaveChangesAsync();

                    // Link to session
                    var session = await context.EventSessions
                        .Where(s => s.EventId == evt.Id && s.SpeakerId == null)
                        .FirstOrDefaultAsync();
                    if (session != null)
                    {
                        session.SpeakerId = speaker.Id;
                    }

                    // Expense for speaker
                    context.ExpenseSpeakers.Add(new ExpenseSpeaker
                    {
                        EventId = evt.Id,
                        SpeakerName = name,
                        Salary = random.Next(5, 15) * 1000000,
                        TravelCost = random.Next(1, 5) * 1000000,
                        StayCost = random.Next(2, 6) * 1000000
                    });
                }
            }
            else if (evt.Type == EventType.Sport)
            {
                // Teams & Matches
                var teamNames = new[]
                {
                    ("Red Lions", "John Captain"),
                    ("Blue Sharks", "Mike Captain"),
                    ("Green Eagles", "Sarah Captain"),
                    ("Yellow Tigers", "Tom Captain")
                };

                var selectedTeams = teamNames.OrderBy(x => random.Next()).Take(random.Next(2, 4)).ToList();
                var teams = new List<Team>();

                foreach (var (name, captain) in selectedTeams)
                {
                    var team = new Team
                    {
                        EventId = evt.Id,
                        Name = name,
                        CaptainName = captain,
                        LogoUrl = $"https://ui-avatars.com/api/?name={name}&background=random"
                    };
                    context.Teams.Add(team);
                    teams.Add(team);
                }
                await context.SaveChangesAsync();

                // Matches
                if (teams.Count >= 2)
                {
                    for (int i = 0; i < teams.Count - 1; i++)
                    {
                        for (int j = i + 1; j < teams.Count; j++)
                        {
                            var match = new Match
                            {
                                EventId = evt.Id,
                                TeamAId = teams[i].Id,
                                TeamBId = teams[j].Id,
                                StartTime = evt.StartDate.AddHours(random.Next(0, 4)),
                                RoundName = random.Next(100) > 50 ? "Final" : "Semi-Final",
                                Status = isPast ? "Finished" : "Scheduled",
                                ScoreA = isPast ? random.Next(0, 5) : 0,
                                ScoreB = isPast ? random.Next(0, 5) : 0
                            };
                            context.Matches.Add(match);
                        }
                    }
                }

                // Awards
                context.ExpenseAwards.Add(new ExpenseAward
                {
                    EventId = evt.Id,
                    AwardName = "Gold Cup",
                    UnitPrice = random.Next(3, 8) * 1000000
                });
                context.ExpenseAwards.Add(new ExpenseAward
                {
                    EventId = evt.Id,
                    AwardName = "Silver Medal",
                    UnitPrice = random.Next(1, 3) * 1000000
                });
            }
            else if (evt.Type == EventType.Exhibition)
            {
                // Exhibitors & Booths
                var exhibitorNames = new[]
                {
                    ("Samsung", "samsung@email.com"),
                    ("Apple", "apple@email.com"),
                    ("Microsoft", "microsoft@email.com"),
                    ("Google", "google@email.com"),
                    ("Amazon", "amazon@email.com"),
                    ("Tesla", "tesla@email.com")
                };

                var selectedExhibitors = exhibitorNames.OrderBy(x => random.Next()).Take(random.Next(3, 7)).ToList();
                foreach (var (name, email) in selectedExhibitors)
                {
                    var exhibitor = new Exhibitor
                    {
                        CompanyName = name,
                        ContactPerson = $"{name} Representative",
                        Phone = $"090{random.Next(1000000, 9999999)}",
                       
                        LogoUrl = $"https://logo.clearbit.com/{name.ToLower()}.com",
                        Website = $"https://www.{name.ToLower()}.com"
                    };
                    context.Exhibitors.Add(exhibitor);
                    await context.SaveChangesAsync();

                    // Create booths
                    string boothName = $"{((char)('A' + random.Next(0, 5)))}-{random.Next(1, 50):D2}";
                    context.Booths.Add(new Booth
                    {
                        EventId = evt.Id,
                        Name = boothName,
                        Category = random.Next(100) > 70 ? "VIP" : "Standard",
                        Price = random.Next(10, 30) * 1000000,
                        Status = "Booked",
                        ExhibitorId = exhibitor.Id
                    });
                }

                // Add some available booths
                for (int i = 0; i < random.Next(2, 5); i++)
                {
                    string boothName = $"{((char)('A' + random.Next(0, 5)))}-{random.Next(1, 50):D2}";
                    context.Booths.Add(new Booth
                    {
                        EventId = evt.Id,
                        Name = boothName,
                        Category = "Standard",
                        Price = random.Next(5, 15) * 1000000,
                        Status = "Available"
                    });
                }

                // Setup expenses
                context.ExpenseSetups.Add(new ExpenseSetup
                {
                    EventId = evt.Id,
                    ItemName = "Booth Construction",
                    Cost = random.Next(30, 80) * 1000000
                });
            }
            else if (evt.Type == EventType.IndustrialVisit)
            {
                // Vehicles
                var vehicleNames = new[]
                {
                    ("Bus 01", "John Smith", "59B-12345", 45),
                    ("Bus 02", "Michael Johnson", "59B-12346", 45),
                    ("Bus 03", "David Williams", "59B-12347", 45)
                };

                var selectedVehicles = vehicleNames.OrderBy(x => random.Next()).Take(random.Next(2, 4)).ToList();
                foreach (var (name, driver, plate, capacity) in selectedVehicles)
                {
                    context.Vehicles.Add(new Vehicle
                    {
                        EventId = evt.Id,
                        Name = name,
                        DriverName = driver,
                        PlateNumber = plate,
                        Capacity = capacity
                    });
                }

                // Logistics expenses
                context.ExpenseLogistics.Add(new ExpenseLogistic
                {
                    EventId = evt.Id,
                    ItemName = "Bus Rental",
                    Cost = random.Next(5, 12) * 1000000,
                    Vendor = "Travel Co."
                });
                context.ExpenseLogistics.Add(new ExpenseLogistic
                {
                    EventId = evt.Id,
                    ItemName = "Lunch Catering",
                    Cost = random.Next(2, 5) * 1000000,
                    Vendor = "Catering Services"
                });
            }
            else if (evt.Type == EventType.TeamBuilding)
            {
                // Games
                var gameNames = new[]
                {
                    ("Tug of War", "Two teams pull the rope, the team that pulls the other team across the white line wins."),
                    ("Sack Race", "Jump in a sack from the starting line to the finish line."),
                    ("Blindfold Duck Catching", "Blindfolded person catches others within a circle."),
                    ("Ball Passing", "Pass the ball overhead, the fastest team wins.")
                };

                var selectedGames = gameNames.OrderBy(x => random.Next()).Take(random.Next(2, 4)).ToList();
                foreach (var (name, rules) in selectedGames)
                {
                    var game = new Game
                    {
                        EventId = evt.Id,
                        Name = name,
                        Rules = rules,
                        MaxPoints = 100
                    };
                    context.Games.Add(game);
                    await context.SaveChangesAsync();

                    // Game scores for teams (if teams exist)
                    var teams = await context.Teams.Where(t => t.EventId == evt.Id).ToListAsync();
                    if (!teams.Any())
                    {
                        // Create teams for team building
                        for (int t = 0; t < random.Next(2, 4); t++)
                        {
                            var team = new Team
                            {
                                EventId = evt.Id,
                                Name = $"Team {((char)('A' + t))}",
                                CaptainName = $"Captain {t + 1}"
                            };
                            context.Teams.Add(team);
                        }
                        await context.SaveChangesAsync();
                        teams = await context.Teams.Where(t => t.EventId == evt.Id).ToListAsync();
                    }

                    foreach (var team in teams)
                    {
                        context.GameScores.Add(new GameScore
                        {
                            GameId = game.Id,
                            TeamId = team.Id,
                            Score = random.Next(50, 100)
                        });
                    }
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
