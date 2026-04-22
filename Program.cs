using Microsoft.AspNetCore.Http.Features;
using VoiceMeetGemini.Services;
using VoiceMeetGemini.Models;


// ======================================================
// ⚙️  EASY TOGGLE: SWITCH BETWEEN REAL AND FAKE SERVICES
// ======================================================
// Set this to 'false' to use REAL Gemini API
// Set this to 'true' to use FAKE services (for testing without using API quota)
const bool USE_FAKE_SERVICES = false;


var builder = WebApplication.CreateBuilder(args);

// ======================================================
// ✅ REGISTER GEMINI SETTINGS (IMPORTANT)
// Reads "Gemini" section from appsettings.json
// ======================================================
builder.Services.Configure<GeminiSettings>(
    builder.Configuration.GetSection("Gemini"));


if (USE_FAKE_SERVICES)
{
    Console.WriteLine("\n🎭 ============================================");
    Console.WriteLine("   TESTING MODE: USING FAKE SERVICES!");
    Console.WriteLine("   ✅ No API calls will be made");
    Console.WriteLine("   🔧 Update USE_FAKE_SERVICES = false to use real API");
    Console.WriteLine("   ============================================🎭\n");
    
    builder.Services.AddScoped<IGeminiASRService, FakeGeminiASRService>();
    builder.Services.AddScoped<IGeminiService, FakeGeminiService>();
}
else
{
    Console.WriteLine("\n🔴 ============================================");
    Console.WriteLine("   PRODUCTION MODE: USING REAL GEMINI API!");
    Console.WriteLine("   ⚠️  API calls WILL be made");
    Console.WriteLine("   🔧 Update USE_FAKE_SERVICES = true to use fake services");
    Console.WriteLine("   ============================================🔴\n");
    
    builder.Services.AddScoped<IGeminiASRService, GeminiASRService>();
    builder.Services.AddScoped<IGeminiService, GeminiService>();
}

// Add MVC
builder.Services.AddControllersWithViews();

// ======================================================
// ALLOW LARGE FILE UPLOADS
// ======================================================

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 10L * 1024 * 1024 * 1024; // 10GB
});

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 10L * 1024 * 1024 * 1024; // 10GB
});


var app = builder.Build();

// ======================================================
// HTTP PIPELINE
// ======================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// Default route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Meeting}/{action=Index}/{id?}");

app.Run();


