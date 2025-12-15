using System.Text;
using System.Text.Json;
using EventManagementSystem.Data;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers; // Thư viện để thêm Header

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
            var apiKey = _config["Gemini:ApiKey"];
            if (string.IsNullOrEmpty(apiKey))
            {
                return "AI Error: API Key is missing in appsettings.json.";
            }

            // URL mới không chứa API Key
            var url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateContent";
            try
            {
                // 1. LẤY DỮ LIỆU TỪ DATABASE (RAG)
                var upcomingEvents = await _context.Events
                    .Include(e => e.Room)
                    .Where(e => e.StartDate >= DateTime.Now)
                    .OrderBy(e => e.StartDate)
                    .Take(5)
                    .Select(e => new { e.Name, Time = e.StartDate.ToString("yyyy-MM-dd HH:mm"), Location = e.Room.Name })
                    .ToListAsync();

                // 2. XÂY DỰNG PROMPT
                string dataContext = "Current System Data:\n";
                foreach (var evt in upcomingEvents)
                {
                    dataContext += $"- Event: '{evt.Name}' at {evt.Location} on {evt.Time}.\n";
                }

                string systemPrompt = @"You are 'Evie', the virtual assistant for Evensys. 
                Answer user questions based ONLY on the data provided below. 
                Keep answers short and in English. If you don't know, suggest contacting support.";

                string fullPrompt = $"{systemPrompt}\n\n{dataContext}\n\nUser Question: {userQuestion}";

                // 3. TẠO REQUEST BODY
                var requestBody = new
                {
                    contents = new[] { new { parts = new[] { new { text = fullPrompt } } } },
                    safetySettings = new[] {
                        new { category = "HARM_CATEGORY_HARASSMENT", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_HATE_SPEECH", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_SEXUALLY_EXPLICIT", threshold = "BLOCK_NONE" },
                        new { category = "HARM_CATEGORY_DANGEROUS_CONTENT", threshold = "BLOCK_NONE" }
                    }
                };

                // 4. CHUẨN BỊ HTTP REQUEST (GỒM HEADER)
                var request = new HttpRequestMessage(HttpMethod.Post, url);

                // Thêm Header 'x-goog-api-key'
                request.Headers.Add("x-goog-api-key", apiKey);

                // Thêm Content-Type và Body
                request.Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                // 5. GỬI YÊU CẦU
                var response = await _httpClient.SendAsync(request);

                // 6. XỬ LÝ KẾT QUẢ
                var jsonResponse = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(jsonResponse);
                    if (doc.RootElement.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
                    {
                        var text = candidates[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
                        return text ?? "Sorry, I received an empty response.";
                    }
                    else
                    {
                        Console.WriteLine("Gemini Blocked: " + jsonResponse);
                        return "I can't answer that. It might violate content policies.";
                    }
                }
                else
                {
                    Console.WriteLine("Gemini API Error: " + jsonResponse);
                    return "Sorry, the AI service is unavailable. Check API key or network.";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("General Error: " + ex.Message);
                return "An error occurred while contacting the AI service.";
            }
        }
    }
}