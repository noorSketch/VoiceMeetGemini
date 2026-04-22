namespace VoiceMeetGemini.Services
{
    public interface IGeminiASRService
    {
        Task<string> TranscribeAudio(IFormFile file);
    }
}
