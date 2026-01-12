using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using Microsoft.AspNetCore.SignalR;

namespace EventManagementSystem.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<EventHub> _hubContext;

        public NotificationService(ApplicationDbContext context, IHubContext<EventHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        public async Task NotifyUser(string userId, string title, string message, string link = "#")
        {
            // 1. Lưu vào Database
            var noti = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                Link = link,
                CreatedAt = DateTime.Now,
                IsRead = false
            };
            _context.Notifications.Add(noti);
            await _context.SaveChangesAsync();

            // 2. Bắn SignalR tới riêng User đó (Realtime)
            await _hubContext.Clients.User(userId).SendAsync("ReceiveUserNotification", title, message);
        }
    }
}