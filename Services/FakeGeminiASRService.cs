namespace VoiceMeetGemini.Services
{
    // ==========================================================
    // SERVICE: FakeGeminiASRService (FOR TESTING WITHOUT API USAGE)
    // PURPOSE: Return hardcoded transcript
    // ==========================================================
    public class FakeGeminiASRService : IGeminiASRService
    {
        public FakeGeminiASRService()
        {
            Console.WriteLine("🔑 FakeGeminiASRService initialized (TESTING MODE - NO API USAGE)");
        }

        public Task<string> TranscribeAudio(IFormFile file)
        {
            Console.WriteLine("\n==== FAKE GEMINI AUDIO TRANSCRIPTION START ====");
            Console.WriteLine("⚠️  USING FAKE SERVICE - NO API CALLS MADE ⚠️");

            if (file == null || file.Length == 0)
            {
                throw new Exception("Invalid audio file");
            }

            Console.WriteLine($"📁 File Name : {file.FileName}");
            Console.WriteLine($"📦 File Size : {file.Length} bytes");
            Console.WriteLine("⏭️  Skipping audio upload to Gemini API (FAKE)");

            string fakeTranscript = GetFakeTranscript();

            Console.WriteLine("\n===== FAKE TRANSCRIPTION RESULT =====");
            Console.WriteLine("🆔 Response ID        : fake-transcription-67890");
            Console.WriteLine("🤖 Model              : gemini-2.5-flash (FAKE)");
            Console.WriteLine("\n📊 Token Usage (Fake)");
            Console.WriteLine("Input Tokens         : 0");
            Console.WriteLine("Output Tokens        : 0");
            Console.WriteLine("\n📝 Transcribed Text");
            Console.WriteLine("----------------------------------");
            Console.WriteLine(fakeTranscript);
            Console.WriteLine("----------------------------------");
            Console.WriteLine("✅ Fake transcription completed successfully");

            return Task.FromResult(fakeTranscript);
        }

        private string GetFakeTranscript()
        {
            return @"Good morning everyone. Thank you for joining the meeting today.

Let's start with the project status update. We're currently 85% through this sprint. 
We have 2 critical bugs remaining from the last sprint that need immediate attention.
The new feature development is progressing well and should be on track for the next release.

Next, I'd like to discuss the UI and UX review. The new dashboard layout has been approved by stakeholders.
We have some color scheme adjustments pending that we'll incorporate in the next iteration.
However, we need to prioritize mobile responsiveness testing as there are still some issues we've identified.

John, can you update us on the download functionality testing?

Sure. The PDF export is working correctly with no issues reported so far.
The Word document format is ready for production. Excel export is still in the final testing phase.
We should have all export formats stable by the end of this week.

Great! So for action items:
First, we need to fix the remaining critical bugs by April 2nd.
Second, complete all mobile testing by April 3rd.
Third, finalize the export formatting by April 4th.
And finally, let's schedule the next review meeting for April 1st.

Everyone clear? Any questions? 

Let's continue with the current sprint deliverables and begin the testing phase next week.
We should be ready for production deployment shortly after. Thank you all for your hard work.

This meeting is now adjourned.";
        }
    }
}
