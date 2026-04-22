using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VoiceMeetGemini.Models;

namespace VoiceMeetGemini.Services
{
    // ==========================================================
    // SERVICE: GeminiService
    // PURPOSE: Communicate with Gemini API to generate minutes
    // ==========================================================
    public class GeminiService : IGeminiService
    {
        // ✅ Holds all config from appsettings.json
        private readonly GeminiSettings _settings;

        // ==========================================================
        // ✅ CONSTRUCTOR
        // Reads ApiKey + Model from appsettings.json
        // ==========================================================
        public GeminiService(IOptions<GeminiSettings> options)
        {
            _settings = options.Value;

            if (string.IsNullOrEmpty(_settings.ApiKey))
                throw new Exception("API Key missing");

            if (string.IsNullOrEmpty(_settings.TextModel))
                throw new Exception("Model missing");

            Console.WriteLine($"🤖 Using Model: {_settings.TextModel}");
        }

        // ==========================================================
        // METHOD: GenerateMeetingMinutes
        // PURPOSE: Send transcript + optional format image → Gemini → return formatted minutes
        // ==========================================================
        public async Task<string> GenerateMeetingMinutes(
            string transcript,
            string formatPrompt,
            string language,
            IFormFile? uploadedFile = null)
        {
            Console.WriteLine("\n==== GEMINI GENERATION START ====");

            try
            {
                // ==================================================
                // ✅ PROMPT BUILDING
                // ==================================================
                // Build language-specific instruction for strict enforcement
                string outputConstraint = "Return ONLY raw HTML. Do NOT include markdown, code blocks, or ``` symbols.";
                string languageConstraint = language == "MY"
                    ? "IMPORTANT: Generate the entire output in MALAY ONLY. Every single word, phrase, and sentence must be in Bahasa Melayu. Do NOT use any English words or phrases. The output MUST be 100% Malay. JANGAN GUNAKAN BAHASA INGGERIS LANGSUNG."
                    : "IMPORTANT: Generate the entire output in ENGLISH ONLY. Every single word, phrase, and sentence must be in English. Do NOT use any Malay words or phrases. The output MUST be 100% English.";

                // Strict anti-hallucination instruction
                string antiHallucinationConstraint = @"⚠️ CRITICAL CONSTRAINT - NO HALLUCINATION ALLOWED:
- ONLY extract and use information that is explicitly stated in the provided Transcript below.
- Do NOT fabricate, assume, invent, or create any names, dates, times, numbers, decisions, or action items.
- If information is missing (like names, dates, or specific details), do NOT create placeholders or fake data.
- If a section has no data in the transcript, leave it blank or state 'Not mentioned in transcript'.
- Do NOT guess, assume context, or add typical details. Be strict - only use what is actually said.
- Do NOT hallucinate attendees, dates, times, agenda items, or any other information.";

                // Build prompt sent to Gemini
                string prompt = $@"{languageConstraint}

{antiHallucinationConstraint}

{outputConstraint}

{formatPrompt}

Transcript:
{transcript}
";

                if (uploadedFile != null && uploadedFile.Length > 0)
                {
                    prompt += "\n\n📎 FORMAT REFERENCE: Use the provided format reference image/PDF below as a guide for structuring the meeting minutes. Follow the layout, sections, and format shown in the uploaded document.";
                }

                Console.WriteLine($"🧠 Prompt Length: {prompt.Length}");

                // Build Gemini request body with optional image
                var parts = new List<object>
                {
                    new { text = prompt }
                };

                // If file is uploaded, convert to base64 and add as image
                if (uploadedFile != null && uploadedFile.Length > 0)
                {
                    try
                    {
                        Console.WriteLine($"📎 Processing uploaded file: {uploadedFile.FileName}");

                        byte[] fileBytes;
                        using (var ms = new MemoryStream())
                        {
                            await uploadedFile.CopyToAsync(ms);
                            fileBytes = ms.ToArray();
                        }

                        string base64File = Convert.ToBase64String(fileBytes);
                        string fileExtension = Path.GetExtension(uploadedFile.FileName).ToLower();
                        
                        // Determine MIME type
                        string mimeType = fileExtension switch
                        {
                            ".pdf" => "application/pdf",
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".gif" => "image/gif",
                            ".webp" => "image/webp",
                            _ => "application/octet-stream"
                        };

                        Console.WriteLine($"📎 File Type: {mimeType}, Size: {fileBytes.Length} bytes");

                        // Add file as inline data to the request
                        parts.Add(new
                        {
                            inlineData = new
                            {
                                mimeType = mimeType,
                                data = base64File
                            }
                        });

                        Console.WriteLine("✅ File converted to base64 and included in request");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"⚠️ Failed to process uploaded file: {ex.Message}");
                        // Continue without file if processing fails
                    }
                }

                // ==================================================
                // ✅ REQUEST BODY
                // ==================================================
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = parts.ToArray()
                        }
                    }
                };

                var json = JsonSerializer.Serialize(requestBody);

                using HttpClient client = new HttpClient();

                Console.WriteLine("📡 Sending request to Gemini API...");

                var response = await client.PostAsync(
                    $"https://generativelanguage.googleapis.com/v1beta/models/{_settings.TextModel}:generateContent?key={_settings.ApiKey}",
                    new StringContent(json, Encoding.UTF8, "application/json")
                );

                var result = await response.Content.ReadAsStringAsync();

                using var doc = JsonDocument.Parse(result);

                // Extract generated text
                var text = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();


                // تنظيف markdown code block dari Gemini
                if (!string.IsNullOrEmpty(text))
                {
                    text = text
                        .Replace("```html", "")
                        .Replace("```", "")
                        .Trim();
                }    

                // Extract metadata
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

                // ==============================
                // CLEAN DEVELOPER LOG
                // ==============================
                Console.WriteLine("\n===== GEMINI RESPONSE SUMMARY =====");

                Console.WriteLine($"🆔 Response ID        : {responseId}");
                Console.WriteLine($"🤖 Model Used         : {_settings.TextModel}");

                Console.WriteLine("\n📊 Token Usage");
                Console.WriteLine($"Prompt Tokens        : {promptTokens}");
                Console.WriteLine($"Candidate Tokens     : {candidateTokens}");
                Console.WriteLine($"Total Tokens         : {totalTokens}");
                if (thoughtsTokens > 0)
                {
                    Console.WriteLine($"Thought Tokens       : {thoughtsTokens}");
                }

                Console.WriteLine("\n📝 Generated Minutes");
                Console.WriteLine("----------------------------------");
                Console.WriteLine(text);
                Console.WriteLine("----------------------------------");

                Console.WriteLine("✅ Gemini minutes generated successfully");


                return text ?? "❌ Gemini returned empty response";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"🔥 Gemini Error: {ex.Message}");
                return $"❌ Gemini Error: {ex.Message}";
            }
        }
    }
}