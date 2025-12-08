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

            // 1. Đảm bảo Database đã tạo
            context.Database.EnsureCreated();

            // Nếu đã có dữ liệu thì không Seed lại (Hoặc bạn có thể xóa DB đi để chạy lại từ đầu)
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

            // ==========================================
            // 2. TẠO TÀI KHOẢN
            // ==========================================
            var users = new Dictionary<string, AppUser>();

            // Hàm Helper để tạo User nhanh
            async Task CreateUser(string key, string name, string role)
            {
                var email = $"{key}@evensys.com";
                var user = new AppUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true };
                await userManager.CreateAsync(user, "Password@123");
                await userManager.AddToRoleAsync(user, role);
                users[key] = user;
            }

            await CreateUser("admin", "System Administrator", "Admin");
            await CreateUser("manager", "Sarah Event Manager", "EventManager");
            await CreateUser("staff1", "John Staff", "Staff");
            await CreateUser("staff2", "Emily Staff", "Staff");
            await CreateUser("user1", "Alex Attendee", "User");

            // ==========================================
            // 3. TẠO PHÒNG (ROOMS)
            // ==========================================
            var rooms = new List<Room>
            {
                new Room { Name = "Grand Ballroom", Capacity = 500, Location = "Floor 1, Main Hall", Description = "Luxury hall for weddings and conferences." },
                new Room { Name = "Tech Lab A", Capacity = 50, Location = "Floor 2, Wing B", Description = "High-tech computer lab." },
                new Room { Name = "Outdoor Stadium", Capacity = 2000, Location = "West Campus", Description = "Open air space for sports." }
            };
            context.Rooms.AddRange(rooms);

            // ==========================================
            // 4. TẠO THIẾT BỊ (EQUIPMENTS) - CẬP NHẬT MỚI
            // ==========================================
            var equipments = new List<Equipment>
            {
                new Equipment {
                    Name = "Wireless Microphone Set",
                    TotalQuantity = 20,
                    Category = EquipmentCategory.Audio,
                    Brand = "Shure",
                    SerialNumber = "AUDIO-001",
                    ImageUrl = "https://images.unsplash.com/photo-1590845947698-8924d7409b56?auto=format&fit=crop&w=500&q=60"
                },
                new Equipment {
                    Name = "4K Projector",
                    TotalQuantity = 5,
                    Category = EquipmentCategory.Visual,
                    Brand = "Epson",
                    SerialNumber = "VIS-PRO-05",
                    ImageUrl = "https://images.unsplash.com/photo-1517502166878-35c93c0032fa?auto=format&fit=crop&w=500&q=60"
                },
                new Equipment {
                    Name = "JBL Stage Speaker",
                    TotalQuantity = 10,
                    Category = EquipmentCategory.Audio,
                    Brand = "JBL",
                    SerialNumber = "SPK-JBL-99",
                    BrokenQuantity = 1, // Giả lập 1 cái bị hỏng
                    ImageUrl = "https://images.unsplash.com/photo-1520523839774-61d58567f1ee?auto=format&fit=crop&w=500&q=60"
                },
                new Equipment {
                    Name = "Dell XPS Laptop",
                    TotalQuantity = 10,
                    Category = EquipmentCategory.IT,
                    Brand = "Dell",
                    SerialNumber = "IT-LAP-01",
                    MaintenanceQuantity = 1 // Giả lập 1 cái đang sửa
                },
                new Equipment {
                    Name = "LED Screen P3",
                    TotalQuantity = 50,
                    Category = EquipmentCategory.Visual,
                    Description = "Module LED 50x50cm"
                },
                new Equipment {
                    Name = "Banquet Chair",
                    TotalQuantity = 200,
                    Category = EquipmentCategory.Furniture,
                    Brand = "Hoa Phat"
                }
            };
            context.Equipments.AddRange(equipments);
            await context.SaveChangesAsync();

            // ==========================================
            // 5. TẠO SỰ KIỆN MẪU
            // ==========================================
            var events = new List<Event>
            {
                new Event {
                    Name = "Global Tech Summit 2025",
                    Description = "The biggest tech conference of the year.",
                    Type = EventType.Workshop,
                    StartDate = DateTime.Now.AddDays(10),
                    EndDate = DateTime.Now.AddDays(10).AddHours(8),
                    IsActive = true,
                    RoomId = rooms[0].Id,
                    CreatorId = users["manager"].Id,
                    EstimatedBudget = 500000000,
                    GrantAmount = 200000000,
                    TicketPrice = 1000000 // 1 triệu vé
                },
                new Event {
                    Name = "Charity Football Match",
                    Description = "Friendly match for charity fundraising.",
                    Type = EventType.Sport,
                    StartDate = DateTime.Now.AddDays(20),
                    EndDate = DateTime.Now.AddDays(20).AddHours(3),
                    IsActive = true,
                    RoomId = rooms[2].Id,
                    CreatorId = users["manager"].Id,
                    TicketPrice = 50000
                }
            };
            context.Events.AddRange(events);
            await context.SaveChangesAsync();

            // ==========================================
            // 6. TẠO DỮ LIỆU LIÊN KẾT (ASSIGNMENT, TASK, BUDGET...)
            // ==========================================

            // Gán Staff
            context.StaffAssignments.Add(new StaffAssignment { EventId = events[0].Id, StaffId = users["staff1"].Id, Role = "Logistics" });

            // Gán Thiết bị cho sự kiện (Quan trọng để test Available Quantity)
            context.EventEquipments.Add(new EventEquipment { EventId = events[0].Id, EquipmentId = equipments[0].Id, QuantityUsed = 5 }); // Mượn 5 Mic

            // Tạo Task
            context.Tasks.Add(new TaskItem { Title = "Setup Stage Audio", EventId = events[0].Id, Phase = "PreEvent", Status = "Pending", Deadline = events[0].StartDate.AddDays(-1) });

            await context.SaveChangesAsync();
        }
    }
}