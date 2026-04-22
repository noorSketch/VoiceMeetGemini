namespace VoiceMeetGemini.Services
{
    // ==========================================================
    // SERVICE: FakeGeminiService (FOR TESTING WITHOUT API USAGE)
    // PURPOSE: Return hardcoded meeting minutes
    // ==========================================================
    public class FakeGeminiService : IGeminiService
    {
        public FakeGeminiService()
        {
            Console.WriteLine("🔑 FakeGeminiService initialized (TESTING MODE - NO API USAGE)");
        }

        public Task<string> GenerateMeetingMinutes(
            string transcript,
            string formatPrompt,
            string language,
            IFormFile? uploadedFile = null)
        {
            Console.WriteLine("\n==== FAKE GEMINI GENERATION START ====");
            Console.WriteLine("⚠️  USING FAKE SERVICE - NO API CALLS MADE ⚠️");

            if (uploadedFile != null && uploadedFile.Length > 0)
                Console.WriteLine($"📎 Fake Service: Ignoring uploaded file {uploadedFile.FileName}");

            string fakeMinutes = language == "MY" ? GetFakeMalayMinutes() : GetFakeEnglishMinutes();

            Console.WriteLine("\n===== FAKE GEMINI RESPONSE =====");
            Console.WriteLine("🆔 Response ID        : fake-response-12345");
            Console.WriteLine("🤖 Model Version      : gemini-2.5-flash (FAKE)");
            Console.WriteLine("\n📊 Token Usage (Fake)");
            Console.WriteLine("Prompt Tokens        : 0");
            Console.WriteLine("Candidate Tokens     : 0");
            Console.WriteLine("Total Tokens         : 0");
            Console.WriteLine("\n📝 Generated Minutes");
            Console.WriteLine("----------------------------------");
            Console.WriteLine(fakeMinutes);
            Console.WriteLine("----------------------------------");
            Console.WriteLine("✅ Fake minutes generated successfully");

            return Task.FromResult(fakeMinutes);
        }

        private string GetFakeEnglishMinutes()
        {
            return @"# MEETING MINUTES

## Meeting Details
- **Date**: March 30, 2026
- **Time**: 2:00 PM - 3:30 PM
- **Duration**: 1 hour 30 minutes
- **Location**: Virtual Meeting

## Attendees
- John Smith (Project Manager)
- Sarah Johnson (Developer)
- Mike Chen (Designer)
- Emily Rodriguez (QA Lead)

## Agenda Items

### 1. Project Status Update
- Current sprint progress: 85% complete
- 2 critical bugs remaining from last sprint
- New feature development on track

### 2. UI/UX Review
- New dashboard layout approved
- Color scheme adjustments pending
- Mobile responsiveness needs testing

### 3. Download Functionality Testing
- Export to PDF working correctly
- Word document format ready
- Excel export in final testing phase

## Action Items
- [ ] Fix remaining critical bugs (Due: April 2)
- [ ] Complete mobile testing (Due: April 3)
- [ ] Finalize export formatting (Due: April 4)
- [ ] Schedule next review meeting (Due: April 1)

## Next Steps
- Continue with current sprint deliverables
- Begin testing phase next week
- Prepare for production deployment

## Notes
This is a FAKE/HARDCODED response for UI/Download testing purposes. Switch to real GeminiService when ready for actual API usage.";
        }

        private string GetFakeMalayMinutes()
        {
            return @"# MINIT MESYUARAT

## Butiran Mesyuarat
- **Tarikh**: 30 Mac 2026
- **Waktu**: 2:00 PTG - 3:30 PTG
- **Tempoh**: 1 jam 30 minit
- **Lokasi**: Mesyuarat Maya

## Peserta Hadir
- Ahmad Bin Mansur (Pengurus Projek)
- Siti Nurhaliza (Pembangun)
- Chen Ming (Pereka Bentuk)
- Maria Santos (Ketua Jaminan Kualiti)

## Item Agenda

### 1. Kemaskini Status Projek
- Kemajuan sprint semasa: 85% selesai
- 2 pepijat kritikal masih tinggal dari sprint lepas
- Pembangunan ciri baru mengikut jadual

### 2. Semakan UI/UX
- Susun atur papan pemuka baru diluluskan
- Penyesuaian skema warna menunggu
- Responsif mudah alih memerlukan pengujian

### 3. Pengujian Fungsi Muat Turun
- Eksport ke PDF berfungsi dengan baik
- Format dokumen Word siap
- Eksport Excel dalam fasa pengujian akhir

## Item Tindakan
- [ ] Betulkan pepijat kritikal yang tinggal (Perlu: 2 April)
- [ ] Selesaikan pengujian mudah alih (Perlu: 3 April)
- [ ] Finaliskan pemformatan eksport (Perlu: 4 April)
- [ ] Jadualkan mesyuarat semakan seterusnya (Perlu: 1 April)

## Langkah Seterusnya
- Teruskan dengan penghantaran sprint semasa
- Mulakan fasa pengujian minggu depan
- Bersedia untuk pelaksanaan pengeluaran

## Catatan
Ini adalah respons PALSU/BERKOD KERAS untuk tujuan pengujian UI/Muat Turun. Tukar ke GeminiService sebenar apabila bersedia untuk penggunaan API sebenarnya.";
        }
    }
}
