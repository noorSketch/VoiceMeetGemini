using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json.Linq;

namespace VoiceMeetGemini.Services
{
    // ==========================================================
    // SERVICE: SpeechmaticsService
    // PURPOSE: Communicate with Speechmatics API for transcription
    // ==========================================================
    public class SpeechmaticsService
    {
        private readonly string _apiKey;

        // Constructor - read API key from appsettings.json
        public SpeechmaticsService(IConfiguration config)
        {
            _apiKey = config["Speechmatics:ApiKey"]
                ?? throw new Exception("Speechmatics API Key missing");

            Console.WriteLine("\n🔑 SpeechmaticsService initialized");
        }

        // ==========================================================
        // METHOD: TranscribeAudio
        // PURPOSE: Send audio file → Speechmatics → return transcript
        // ==========================================================
        public async Task<string> TranscribeAudio(IFormFile file)
        {
            Console.WriteLine("\n==== SPEECHMATICS TRANSCRIPTION START ====");

            try
            {
                using var http = new HttpClient();

                // Add authentication header
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _apiKey);

                Console.WriteLine("📡 Creating transcription job...");

                // Request configuration
                var configJson = new
                {
                    type = "transcription",
                    transcription_config = new { language = "auto" }
                };

                // Multipart form to send audio file + config
                var form = new MultipartFormDataContent();

                form.Add(new StringContent(
                    Newtonsoft.Json.JsonConvert.SerializeObject(configJson),
                    Encoding.UTF8,
                    "application/json"
                ), "config");

                form.Add(new StreamContent(file.OpenReadStream()), "data_file", file.FileName);

                // Send request
                var response = await http.PostAsync(
                    "https://asr.api.speechmatics.com/v2/jobs",
                    form
                );

                var json = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"🌐 Job Create Response: {json}");

                if (!response.IsSuccessStatusCode)
                    throw new Exception("Failed to create transcription job");

                // Extract Job ID
                var jobId = JObject.Parse(json)["id"]?.ToString();

                Console.WriteLine($"🆔 Job ID: {jobId}");

                // =========================
                // POLLING FOR RESULT
                // =========================
                string status = "";
                string lastStatus = "";

                while (true)
                {
                    await Task.Delay(3000);

                    var statusRes = await http.GetAsync(
                        $"https://asr.api.speechmatics.com/v2/jobs/{jobId}"
                    );

                    var statusJson = await statusRes.Content.ReadAsStringAsync();

                    status = JObject.Parse(statusJson)["job"]?["status"]?.ToString() ?? "";

                    
                    // Print only when status changes
                    if (status != lastStatus)
                    {
                        Console.WriteLine($"⏳ Status: {status}");
                        lastStatus = status;
                    }

                    if (status == "done")
                        break;

                    if (status == "failed")
                        throw new Exception("Speechmatics transcription failed");
                }

                Console.WriteLine("📥 Fetching transcript...");

                var resultRes = await http.GetAsync(
                    $"https://asr.api.speechmatics.com/v2/jobs/{jobId}/transcript"
                );

                var resultJson = await resultRes.Content.ReadAsStringAsync();

                var resultObj = JObject.Parse(resultJson);

                var results = resultObj["results"];

                StringBuilder transcript = new StringBuilder();

                // Extract words from transcript JSON
                foreach (var item in results!)
                {
                    var type = item["type"]?.ToString();

                    if (type == "word" || type == "punctuation")
                    {
                        var content = item["alternatives"]?[0]?["content"]?.ToString();

                        if (!string.IsNullOrEmpty(content))
                        {
                            if (type == "punctuation")
                                transcript.Append(content);
                            else
                                transcript.Append(" " + content);
                        }
                    }
                }

                Console.WriteLine("✅ Transcript extraction completed");

                return transcript.ToString().Trim();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔥 Speechmatics Error: {ex.Message}");
                throw;
            }
        }
    }
}