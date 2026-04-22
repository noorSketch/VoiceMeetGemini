namespace VoiceMeet.Models
{
    // 👉 This represents incoming request from frontend Generate request
    // Can be JSON or FormData (when file is uploaded)
    public class GenerateMinutesRequest
    {
        // The transcribed text from the audio/video file
        public string Transcript { get; set; } = "";
        
        // Which format option the user selected: "template1", "template2", "custom", or "upload"
        public string FormatChoice { get; set; } = "";

        // If the user chose custom format, this contains the custom prompt text
        public string CustomPrompt { get; set; } = "";

        // Language selection: "EN" for English or "MY" for Malay
        public string Language { get; set; } = "EN";

        // Uploaded file as format reference (image or PDF)
        public IFormFile? UploadedFile { get; set; }
    }
}