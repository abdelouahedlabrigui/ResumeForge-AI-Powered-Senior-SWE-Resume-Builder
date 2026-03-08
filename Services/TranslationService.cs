using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace JobDeconstructor.Services
{
    public interface ITranslationService
    {
        Task<string> TranslateToEnglishAsync(string text, string sourceLanguage);
    }
    public class TranslationService : ITranslationService
    {
        private readonly HttpClient _httpClient;

        public TranslationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }


        public async Task<string> TranslateToEnglishAsync(string text, string sourceLanguage)
        {
            var prompt = $"""
            You are a professional Translator.
            Translate the following text from {sourceLanguage} to English.
            Only return the translated text.

            Text:
            {text}
            """;

            var requestBody = new
            {
                model = "zongwei/gemma3-translator:1b",
                prompt = prompt,
                stream = false
            };

            var response = await _httpClient.PostAsJsonAsync("http://localhost:11434/api/generate", requestBody);
            var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();
            return result?.response ?? string.Empty;
        }
    }

    public class OllamaResponse
    {
        public string response { get; set; } = string.Empty;
    }
}