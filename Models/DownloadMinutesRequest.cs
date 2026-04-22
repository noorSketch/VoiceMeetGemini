namespace VoiceMeet.Models
{
    // Request model for downloading generated meeting minutes as a .docx file
    public class DownloadMinutesRequest
    {
        // The meeting minutes text content to be saved in the Word document
        public string Minutes { get; set; } = "";
    }
}
