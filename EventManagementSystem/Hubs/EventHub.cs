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
        public async Task LockSeat(int eventId, int seatId, bool isLocked)
        {
            // Gửi tín hiệu đến tất cả mọi người đang xem sơ đồ ghế của sự kiện này
            await Clients.All.SendAsync("SeatStatusChanged", eventId, seatId, isLocked);
        }
    }
}