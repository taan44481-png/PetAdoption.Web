using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<PetAdoptionContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PetAdoptionContext>();
    var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<PetAdoption.Web.Models.User>();

    var staff = db.Users.FirstOrDefault(u => u.Email == "staff@tramyeuthuong.vn");
    if (staff == null)
    {
        staff = new PetAdoption.Web.Models.User
        {
            FullName = "Nhân viên Trạm Cứu Hộ",
            Email = "staff@tramyeuthuong.vn",
            Role = "Staff",
            CreatedAt = DateTime.Now
        };
        staff.PasswordHash = hasher.HashPassword(staff, "123456");
        db.Users.Add(staff);
    }
    else if (staff.Role != "Staff")
    {
        staff.Role = "Staff";
    }

    var admin = db.Users.FirstOrDefault(u => u.Email == "admin@tramyeuthuong.vn");
    if (admin == null)
    {
        admin = new PetAdoption.Web.Models.User
        {
            FullName = "Quản trị viên hệ thống",
            Email = "admin@tramyeuthuong.vn",
            Role = "Admin",
            CreatedAt = DateTime.Now
        };
        admin.PasswordHash = hasher.HashPassword(admin, "123456");
        db.Users.Add(admin);
    }
    else if (admin.Role != "Admin")
    {
        admin.Role = "Admin";
    }

    db.SaveChanges();
}

app.Run();