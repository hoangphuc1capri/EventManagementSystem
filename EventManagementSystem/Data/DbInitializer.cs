using EventManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagementSystem.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            // Lấy các dịch vụ cần thiết
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // 1. Đảm bảo Database đã được tạo
            context.Database.EnsureCreated();

            // ==========================================
            // PHẦN 1: TẠO QUYỀN (ROLES) & ADMIN
            // ==========================================

            string[] roleNames = { "Admin", "Staff", "User" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // Tạo tài khoản Admin mặc định
            var adminEmail = "admin@gmail.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Administrator",
                    EmailConfirmed = true,
                    PhoneNumber = "0123456789"
                };

                // Pass mặc định: Admin@123
                var result = await userManager.CreateAsync(adminUser, "Admin@123");

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // ==========================================
            // PHẦN 2: TẠO DỮ LIỆU MẪU (ROOMS & EVENTS)
            // ==========================================

            // Kiểm tra nếu chưa có phòng nào thì tạo mẫu
            if (!context.Rooms.Any())
            {
                var rooms = new List<Room>
                {
                    new Room { Name = "Hội trường lớn A", Capacity = 500, Location = "Tòa nhà Center, Tầng 1", Description = "Hệ thống âm thanh vòm, màn hình LED 500 inch." },
                    new Room { Name = "Phòng họp VIP", Capacity = 50, Location = "Khu B, Tầng 2", Description = "Không gian sang trọng, bàn tròn, cách âm tốt." },
                    new Room { Name = "Sân khấu ngoài trời", Capacity = 1000, Location = "Khuôn viên phía Tây", Description = "Thoáng mát, phù hợp team building." }
                };
                context.Rooms.AddRange(rooms);
                await context.SaveChangesAsync();
            }

            // Kiểm tra nếu chưa có sự kiện nào thì tạo mẫu
            if (!context.Events.Any())
            {
                // Lấy User Admin vừa tạo ở trên để gán làm người tạo
                var admin = await userManager.FindByEmailAsync(adminEmail);
                var roomA = await context.Rooms.FirstOrDefaultAsync(r => r.Name == "Hội trường lớn A");
                var roomB = await context.Rooms.FirstOrDefaultAsync(r => r.Name == "Sân khấu ngoài trời");

                if (admin != null && roomA != null && roomB != null)
                {
                    var events = new List<Event>
                    {
                        new Event
                        {
                            Name = "Hội thảo Công nghệ AI 2025",
                            Description = "Khám phá tương lai của trí tuệ nhân tạo cùng các chuyên gia hàng đầu thế giới. Cơ hội networking tuyệt vời.",
                            ImageUrl = "https://images.unsplash.com/photo-1540575467063-178a50c2df87?auto=format&fit=crop&w=1000&q=80",
                            StartDate = DateTime.Now.AddDays(2), // Diễn ra sau 2 ngày
                            EndDate = DateTime.Now.AddDays(2).AddHours(4),
                            IsActive = true,
                            RoomId = roomA.Id,
                            CreatorId = admin.Id
                        },
                        new Event
                        {
                            Name = "Đêm nhạc Acoustic Mùa Thu",
                            Description = "Thư giãn với những bản tình ca lãng mạn dưới ánh đèn lung linh. Vé vào cửa miễn phí cho sinh viên.",
                            ImageUrl = "https://images.unsplash.com/photo-1501281668745-f7f57925c3b4?auto=format&fit=crop&w=1000&q=80",
                            StartDate = DateTime.Now.AddDays(5), // Diễn ra sau 5 ngày
                            EndDate = DateTime.Now.AddDays(5).AddHours(3),
                            IsActive = true,
                            RoomId = roomB.Id,
                            CreatorId = admin.Id
                        }
                    };
                    context.Events.AddRange(events);
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}