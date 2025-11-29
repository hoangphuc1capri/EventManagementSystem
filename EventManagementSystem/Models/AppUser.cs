using Microsoft.AspNetCore.Identity;
namespace EventManagementSystem.Models
{
    public class AppUser : IdentityUser
	{
        public string FullName { get; set; } = string.Empty; // Gán mặc định chuỗi rỗng
        public string? AvatarUrl { get; set; }
    }
}