using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatbotController : ControllerBase
    {
        [HttpPost("ask")]
        public IActionResult Ask([FromBody] ChatRequest request)
        {
            var question = request.Question.ToLower();
            string answer = "Xin lỗi, tôi chưa hiểu câu hỏi của bạn. Hãy thử hỏi về: sự kiện, đăng ký, vé...";

            // Logic so sánh chuỗi (có thể nâng cấp dùng Fuzzy Search nếu muốn)
            if (question.Contains("xin chào") || question.Contains("hi"))
                answer = "Chào bạn! Tôi là trợ lý ảo EMS. Tôi có thể giúp gì cho bạn?";

            else if (question.Contains("tạo") || question.Contains("tổ chức"))
                answer = "Để tạo sự kiện, bạn cần tài khoản Event Manager. Hãy liên hệ Admin để cấp quyền nhé.";

            else if (question.Contains("đăng ký") || question.Contains("tham gia"))
                answer = "Bạn hãy ra Trang chủ, chọn một sự kiện ưng ý và bấm nút 'Đăng ký tham gia' màu xanh nhé.";

            else if (question.Contains("vé") || question.Contains("qr"))
                answer = "Vé của bạn nằm trong menu 'Vé của tôi'. Bạn có thể in vé hoặc đưa mã QR cho nhân viên check-in.";

            else if (question.Contains("quên mật khẩu"))
                answer = "Đừng lo, hãy bấm vào 'Quên mật khẩu' ở trang Đăng nhập để lấy lại.";

            return Ok(new { answer });
        }
    }

    public class ChatRequest
    {
        public string Question { get; set; } = "";
    }
}