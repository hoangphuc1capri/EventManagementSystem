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

            // 1. Đảm bảo Database đã được tạo
            context.Database.EnsureCreated();

            // 2. Kiểm tra nếu đã có User thì dừng lại (không seed lại)
            if (context.Users.Any())
            {
                return;
            }

            // ==========================================
            // 3. TẠO ROLES (CÁC VAI TRÒ)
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
            // 4. TẠO TÀI KHOẢN MẪU (USERS)
            // ==========================================
            // Password mặc định: Password@123

            // Helper function để tạo user nhanh
            async Task CreateUser(string email, string fullName, string role)
            {
                var user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(user, "Password@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, role);
                }
            }

            // --- Tạo Admin ---
            await CreateUser("admin@ems.com", "System Administrator", "Admin");

            // --- Tạo Event Manager ---
            await CreateUser("manager@ems.com", "Nguyễn Quản Lý (PM)", "EventManager");

            // --- Tạo Staff ---
            await CreateUser("staff1@ems.com", "Trần Hậu Cần", "Staff");
            await CreateUser("staff2@ems.com", "Lê Truyền Thông", "Staff");

            // --- Tạo User (Khách hàng) ---
            await CreateUser("user1@ems.com", "Phạm Khách Hàng", "User");
            await CreateUser("user2@ems.com", "Vũ Vận Động Viên", "User");

            await context.SaveChangesAsync();
        }
    }
}