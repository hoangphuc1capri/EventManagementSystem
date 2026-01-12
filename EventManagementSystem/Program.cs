using EventManagementSystem.Authorization;
using EventManagementSystem.Data;
using EventManagementSystem.Hubs;
using EventManagementSystem.Models;
using EventManagementSystem.Services; // Nhớ dòng này nếu có EmailService
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Kết nối SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));


// ==================================================================
// SỬA LỖI TẠI ĐÂY: Chỉ dùng AddIdentity<AppUser, IdentityRole>
// ==================================================================
builder.Services.AddIdentity<AppUser, IdentityRole>(options => {
    // Cấu hình password đơn giản cho dễ test
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 1;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddDefaultUI(); // Quan trọng: Để kích hoạt giao diện Login/Register có sẵn

// Đăng ký Email Service (nếu đã làm bước gửi mail)
builder.Services.AddTransient<EmailService>();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // Cần thiết cho Identity Pages
builder.Services.AddSignalR(); // 1. Đăng ký dịch vụ
builder.Services.AddSingleton<SentimentService>();
// Đăng ký AI Service
builder.Services.AddHttpClient();
builder.Services.AddScoped<EventManagementSystem.Services.AiService>();
builder.Services.AddScoped<EventManagementSystem.Services.NotificationService>();
// ==================================================================
// AUTHORIZATION POLICIES
// ==================================================================
builder.Services.AddAuthorization(options =>
{
    // Event Management Policies
    options.AddPolicy(Policies.CanManageEvents, policy =>
        policy.RequireRole("Admin", "EventManager"));
    
    options.AddPolicy(Policies.CanCreateEvents, policy =>
        policy.RequireRole("Admin", "EventManager"));
    
    options.AddPolicy(Policies.CanEditOwnEvents, policy =>
        policy.RequireRole("Admin", "EventManager"));
    
    options.AddPolicy(Policies.CanViewAllEvents, policy =>
        policy.RequireRole("Admin", "EventManager", "Staff"));

    // Budget & Finance
    options.AddPolicy(Policies.CanManageBudget, policy =>
        policy.RequireRole("Admin", "EventManager"));
    
    options.AddPolicy(Policies.CanViewFinance, policy =>
        policy.RequireRole("Admin"));

    // Attendance
    options.AddPolicy(Policies.CanManageAttendance, policy =>
        policy.RequireRole("Admin", "EventManager", "Staff"));
    
    options.AddPolicy(Policies.CanCheckIn, policy =>
        policy.RequireRole("Admin", "EventManager", "Staff"));

    // Tasks
    options.AddPolicy(Policies.CanManageTasks, policy =>
        policy.RequireRole("Admin", "EventManager", "Staff"));

    // Dashboard
    options.AddPolicy(Policies.CanViewDashboard, policy =>
        policy.RequireRole("Admin", "EventManager", "Staff"));

    // Equipment
    options.AddPolicy(Policies.CanManageEquipment, policy =>
        policy.RequireRole("Admin", "EventManager"));

    // Incidents
    options.AddPolicy(Policies.CanViewAllIncidents, policy =>
        policy.RequireRole("Admin", "EventManager"));

    // User Management
    options.AddPolicy(Policies.CanManageUsers, policy =>
        policy.RequireRole("Admin"));
});

// Register Resource-Based Authorization Handler
builder.Services.AddScoped<IAuthorizationHandler, EventAuthorizationHandler>();
var app = builder.Build();

// === SEED DATA (Tạo Admin mặc định) ===
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        // Gọi hàm khởi tạo dữ liệu mẫu
        await DbInitializer.Initialize(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi xảy ra khi khởi tạo dữ liệu mẫu.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // Xác thực (Login chưa?)
app.UseAuthorization();  // Phân quyền (Có quyền Admin không?)

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Map các trang Login/Register
app.MapHub<EventHub>("/eventHub"); // 2. Định tuyến Hub

app.Run();