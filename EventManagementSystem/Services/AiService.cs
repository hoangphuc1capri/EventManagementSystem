using System.Text;
using System.Text.Json;
using EventManagementSystem.Data;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;

namespace EventManagementSystem.Services
{
    public class AiService
    {
        private readonly IConfiguration _config;
        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;

        public AiService(IConfiguration config, ApplicationDbContext context)
        {
            _config = config;
            _context = context;
            _httpClient = new HttpClient();
        }

        public async Task<string> AskGemini(string userQuestion)
        {
            // 1. Lấy API Key
            var apiKey = _config["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(apiKey))
            {
                return "AI Configuration Error: API Key is missing. Please check appsettings.json.";
            }

            // URL của Gemini 1.5 Flash (Nhanh và miễn phí)
            var url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

            try
            {
                // 2. LẤY DỮ LIỆU TỪ DATABASE (DATA CONTEXT)
                // Lấy 20 sự kiện mới nhất (cả quá khứ và tương lai) để AI có nhiều dữ liệu nhất có thể
                var eventsData = await _context.Events
                    .Include(e => e.Room)
                    .Where(e => e.IsActive) // Chỉ lấy sự kiện chưa bị hủy
                    .OrderByDescending(e => e.StartDate) // Ưu tiên sự kiện mới
                    .Take(20)
                    .ToListAsync();
                
                var events = eventsData.Select(e => new {
                    e.Name,
                    Time = e.StartDate.ToString("dd/MM/yyyy HH:mm"),
                    Location = e.Room != null ? e.Room.Name ?? "Online" : "Online",
                    Type = e.Type.ToString(),
                    Desc = e.Description ?? "No description"
                }).ToList();

                // 3. XÂY DỰNG VĂN BẢN NGỮ CẢNH (PROMPT CONTEXT)
                var sb = new StringBuilder();
                sb.AppendLine($"Current Date & Time: {DateTime.Now:dd/MM/yyyy HH:mm}"); // Quan trọng: Cho AI biết hôm nay là ngày mấy
                sb.AppendLine("--- EVENSYS DATABASE START ---");

                if (events.Any())
                {
                    foreach (var evt in events)
                    {
                        sb.AppendLine($"[Event] Name: {evt.Name} | Type: {evt.Type} | Date: {evt.Time} | Venue: {evt.Location} | Info: {evt.Desc}");
                    }
                }
                else
                {
                    sb.AppendLine("No events found in the database.");
                }
                sb.AppendLine("--- EVENSYS DATABASE END ---");

                string dataContext = sb.ToString();

                // 4. KỊCH BẢN CHO AI (SYSTEM PROMPT)
                string systemPrompt = @"You are 'Evensys AI', a professional and friendly virtual assistant for an Event Management Platform.
                
                YOUR INSTRUCTIONS:
                1. Answer the user's question based STRICTLY on the 'EVENSYS DATABASE' provided above.
                2. Use the 'Current Date' to determine if an event is 'Upcoming' or 'Past'.
                3. If the user asks about an event not in the list, politely say you don't have info on that specific event.
                4. Keep answers short (under 3 sentences if possible), concise, and in English.
                5. If asked about booking/tickets, tell them to visit the 'Discover' page.
                
                User Question:";

                // Ghép thành nội dung gửi đi
                string fullPrompt = $"{systemPrompt} {userQuestion}\n\nData Context:\n{dataContext}";

                // 5. CẤU HÌNH REQUEST (JSON BODY)
                var requestBody = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = fullPrompt } } }
                    },
                    // Cấu hình an toàn để tránh bị chặn câu trả lời
                    safetySettings = new[]
                    {
                        new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_NONE" }
                    }
                };

                // 6. GỬI HTTP REQUEST
                var request = new HttpRequestMessage(HttpMethod.Post, url);

                // Thêm API Key vào Header (Chuẩn bảo mật)
                request.Headers.Add("x-goog-api-key", apiKey);

                request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                using var response = await _httpClient.SendAsync(request);
                var jsonResponse = await response.Content.ReadAsStringAsync();

                // 7. XỬ LÝ KẾT QUẢ TRẢ VỀ
                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(jsonResponse);

                    // Navigating JSON: candidates[0] -> content -> parts[0] -> text
                    if (doc.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
                    {
                        var candidate = candidates[0];
                        if (candidate.TryGetProperty("content", out var content) &&
                            content.TryGetProperty("parts", out var parts) &&
                            parts.GetArrayLength() > 0)
                        {
                            var text = parts[0].GetProperty("text").GetString();
                            return text ?? "I am thinking, but have nothing to say.";
                        }
                    }

                    // Nếu thành công nhưng không có text -> Có thể bị filter nội dung
                    Console.WriteLine("Gemini Filtered Response: " + jsonResponse);
                    return "I cannot answer this question due to safety policies.";
                }
                else
                {
                    // Lỗi từ phía Google (Sai key, hết quota, server lỗi...)
                    Console.WriteLine("Gemini API Error: " + jsonResponse);
                    return "Sorry, my AI brain is currently offline. Please try again later.";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("AI Service Exception: " + ex.Message);
                return "An internal error occurred while processing your request.";
            }
        }
    }
}