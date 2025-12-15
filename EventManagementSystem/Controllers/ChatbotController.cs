using EventManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace EventManagementSystem.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatbotController : ControllerBase
    {
        private readonly AiService _aiService;

        public ChatbotController(AiService aiService)
        {
            _aiService = aiService;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return BadRequest(new { answer = "Please enter your question." });
            }

            // Gọi AI
            string answer = await _aiService.AskGemini(request.Question);

            return Ok(new { answer });
        }
    }

    public class ChatRequest { public string Question { get; set; } = ""; }
}