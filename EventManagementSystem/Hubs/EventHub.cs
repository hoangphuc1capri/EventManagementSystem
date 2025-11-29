using Microsoft.AspNetCore.SignalR;

namespace EventManagementSystem.Hubs
{
    public class EventHub : Hub
    {
        // Hàm này để Client gọi lên Server (nếu cần)
        public async Task SendMessage(string user, string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", user, message);
        }
    }
}