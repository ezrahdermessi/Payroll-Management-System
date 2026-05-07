using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;
using PayrollMS.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register Repositories
builder.Services.AddScoped<IRepository<Employee>, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IRepository<PayrollRun>, PayrollRunRepository>();
builder.Services.AddScoped<IPayrollRunRepository, PayrollRunRepository>();
builder.Services.AddScoped<IRepository<LeaveRequest>, LeaveRequestRepository>();
builder.Services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
builder.Services.AddScoped<IRepository<SalaryAdvance>, SalaryAdvanceRepository>();
builder.Services.AddScoped<ISalaryAdvanceRepository, SalaryAdvanceRepository>();

// Register generic repositories for other entities
builder.Services.AddScoped<IRepository<PayrollItem>, Repository<PayrollItem>>();
builder.Services.AddScoped<IRepository<EmployeePayrollItem>, Repository<EmployeePayrollItem>>();
builder.Services.AddScoped<IRepository<PayrollRunDetail>, Repository<PayrollRunDetail>>();
builder.Services.AddScoped<IRepository<PayrollItemDetail>, Repository<PayrollItemDetail>>();
builder.Services.AddScoped<IRepository<LeaveType>, Repository<LeaveType>>();
builder.Services.AddScoped<IRepository<Company>, Repository<Company>>();
builder.Services.AddScoped<IRepository<User>, Repository<User>>();
builder.Services.AddScoped<IRepository<Department>, Repository<Department>>();
builder.Services.AddScoped<IRepository<Position>, Repository<Position>>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.EnsureCreated();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseSession();
app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
