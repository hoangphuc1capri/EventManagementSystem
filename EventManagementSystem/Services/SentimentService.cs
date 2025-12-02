namespace EventManagementSystem.Services
{
    public class SentimentService
    {
        // Từ điển từ tích cực
        private readonly List<string> _positiveWords = new List<string>
        {
            "tốt", "hay", "tuyệt", "xịn", "đẹp", "thích", "ngon", "hài lòng", "chuyên nghiệp", "bổ ích", "ok", "good", "great", "excellent"
        };

        // Từ điển từ tiêu cực
        private readonly List<string> _negativeWords = new List<string>
        {
            "tệ", "dở", "chán", "xấu", "ghét", "lâu", "đắt", "kém", "buồn", "thất vọng", "bad", "slow", "poor"
        };

        public string AnalyzeSentiment(string text)
        {
            if (string.IsNullOrEmpty(text)) return "Neutral";

            text = text.ToLower();
            int score = 0;

            foreach (var word in _positiveWords)
            {
                if (text.Contains(word)) score++;
            }

            foreach (var word in _negativeWords)
            {
                if (text.Contains(word)) score--;
            }

            if (score > 0) return "Positive"; // Tích cực
            if (score < 0) return "Negative"; // Tiêu cực
            return "Neutral"; // Trung tính
        }
    }
}