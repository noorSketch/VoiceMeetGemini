
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VoiceMeetGemini.Models;

namespace VoiceMeetGemini.Services
{
    // ==========================================================
    // SERVICE: GeminiASRService
    // PURPOSE: Use Gemini Audio API to convert speech → transcript
    // ==========================================================
    public class GeminiASRService : IGeminiASRService
    {
        // ✅ Holds all config from appsettings.json
        private readonly GeminiSettings _settings;

        // ==========================================================
        // ✅ CONSTRUCTOR
        // Reads ApiKey + Model from appsettings.json
        // ==========================================================
        public GeminiASRService(IOptions<GeminiSettings> options)
        {
            _settings = options.Value;

            if (string.IsNullOrEmpty(_settings.ApiKey))
                throw new Exception("API Key missing");

            if (string.IsNullOrEmpty(_settings.AudioModel))
                throw new Exception("Model missing");

            Console.WriteLine($"🤖 Using Model: {_settings.AudioModel}");
        }

        // ==========================================================
        // METHOD: TranscribeAudio
        // PURPOSE: Send audio → Gemini → return transcript
        // ==========================================================
        public async Task<string> TranscribeAudio(IFormFile file)
        {
            Console.WriteLine("\n==== GEMINI AUDIO TRANSCRIPTION START ====");

            try
            {
                // ===============================================
                // STEP 1 — Validate file
                // ===============================================
                if (file == null || file.Length == 0)
                    throw new Exception("Invalid audio file");

                Console.WriteLine($"📁 File Name : {file.FileName}");
                Console.WriteLine($"📦 File Size : {file.Length} bytes");

                // ===============================================
                // STEP 2 — Convert audio file to Base64
                // Gemini API requires base64 encoded audio
                // ===============================================
                Console.WriteLine("🔄 Converting audio to Base64...");

                string base64Audio;

                using (var memory = new MemoryStream())
                {
                    await file.CopyToAsync(memory);
                    base64Audio = Convert.ToBase64String(memory.ToArray());
                }

                Console.WriteLine("✅ Audio converted to Base64");

                // ===============================================
                // STEP 3 — Prepare Gemini request body
                // ===============================================
                Console.WriteLine("📦 Preparing Gemini request body...");

                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new
                                {
                                    text = "Please transcribe this meeting audio accurately."
                                },
                                new
                                {
                                    inline_data = new
                                    {
                                        mime_type = file.ContentType,
                                        data = base64Audio
                                    }
                                }
                            }
                        }
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);

                // ===============================================
                // STEP 4 — Send request to Gemini API
                // ===============================================
                using var client = new HttpClient();

                Console.WriteLine("📡 Sending audio to Gemini API...");

                var response = await client.PostAsync(
                $"https://generativelanguage.googleapis.com/v1beta/models/{_settings.AudioModel}:generateContent?key={_settings.ApiKey}",
                new StringContent(json, Encoding.UTF8, "application/json")
            );

                var result = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"❌ Gemini API Error: {result}");
                    throw new Exception("Gemini ASR request failed");
                }

                Console.WriteLine("📥 Response received from Gemini");

                // ===============================================
                // STEP 5 — Parse JSON response
                // ===============================================
                using var doc = JsonDocument.Parse(result);

                var transcript = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                if (string.IsNullOrEmpty(transcript))
                    throw new Exception("Transcript empty");

                Console.WriteLine("📝 Transcript extracted successfully");

                // ===============================================
                // STEP 6 — Extract metadata for logging (with safe property access)
                // ===============================================
                var responseId = doc.RootElement.GetProperty("responseId").GetString();
                var modelVersion = doc.RootElement.GetProperty("modelVersion").GetString();

                var usage = doc.RootElement.GetProperty("usageMetadata");

                var promptTokens = usage.GetProperty("promptTokenCount").GetInt32();
                var candidateTokens = usage.GetProperty("candidatesTokenCount").GetInt32();
                var totalTokens = usage.GetProperty("totalTokenCount").GetInt32();
                
                // thoughtsTokenCount may not always be present
                int thoughtsTokens = 0;
                if (usage.TryGetProperty("thoughtsTokenCount", out var thoughtsTokenProp))
                {
                    thoughtsTokens = thoughtsTokenProp.GetInt32();
                }

                // ===============================================
                // CLEAN DEVELOPER LOG
                // ===============================================
                Console.WriteLine("\n===== GEMINI ASR RESPONSE =====");

                Console.WriteLine($"🆔 Response ID        : {responseId}");
                Console.WriteLine($"🤖 Model Used         : {_settings.AudioModel}");

                Console.WriteLine("\n📊 Token Usage");
                Console.WriteLine($"Prompt Tokens        : {promptTokens}");
                Console.WriteLine($"Candidate Tokens     : {candidateTokens}");
                Console.WriteLine($"Total Tokens         : {totalTokens}");
                if (thoughtsTokens > 0)
                {
                    Console.WriteLine($"Thought Tokens       : {thoughtsTokens}");
                }

                Console.WriteLine("\n📝 Transcript Preview");
                Console.WriteLine("----------------------------------");
                Console.WriteLine(transcript);
                Console.WriteLine("----------------------------------");

                Console.WriteLine("✅ Gemini audio transcription completed");

                return transcript;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔥 Gemini ASR Error: {ex.Message}");
                throw;
            }
        }
    }
}