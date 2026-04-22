namespace VoiceMeetGemini.Services
{
    public interface IGeminiService
    {
        Task<string> GenerateMeetingMinutes(
            string transcript,
            string formatPrompt,
            string language,
            IFormFile? uploadedFile = null);
    }
}
