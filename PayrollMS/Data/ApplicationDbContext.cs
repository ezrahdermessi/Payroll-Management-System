using Microsoft.EntityFrameworkCore;
using PayrollMS.Models;

namespace PayrollMS.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees { get; set; }
    public DbSet<PayrollItem> PayrollItems { get; set; }
    public DbSet<EmployeePayrollItem> EmployeePayrollItems { get; set; }
    public DbSet<PayrollRun> PayrollRuns { get; set; }
    public DbSet<PayrollRunDetail> PayrollRunDetails { get; set; }
    public DbSet<PayrollItemDetail> PayrollItemDetails { get; set; }
    public DbSet<LeaveType> LeaveTypes { get; set; }
    public DbSet<LeaveRequest> LeaveRequests { get; set; }
    public DbSet<Company> Companies { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Department> Departments { get; set; }
    public DbSet<Position> Positions { get; set; }
    public DbSet<SalaryAdvance> SalaryAdvances { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasIndex(e => e.EmployeeNo).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<PayrollItem>(entity =>
        {
            entity.HasIndex(e => e.Code).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Username).IsUnique();
        });

        SeedData(modelBuilder);
    }

    private void SeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Company>().HasData(
            new Company
            {
                Id = 1,
                Name = "Your Company Name",
                Address = "123 Business Street",
                City = "Kuala Lumpur",
                State = "Wilayah Persekutuan",
                Country = "Malaysia",
                Phone = "+60 3 1234 5678",
                Email = "info@company.com",
                EpfEmployeeRate = 11.0m,
                EpfEmployerRate = 13.0m,
                SocsoEmployeeRate = 0.5m,
                SocsoEmployerRate = 1.75m,
                CreatedAt = DateTime.UtcNow
            }
        );

        modelBuilder.Entity<PayrollItem>().HasData(
            new PayrollItem { Id = 1, Name = "Housing Allowance", Code = "HA", Type = "Allowance", IsTaxable = true, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 2, Name = "Transport Allowance", Code = "TA", Type = "Allowance", IsTaxable = true, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 3, Name = "Meal Allowance", Code = "MA", Type = "Allowance", IsTaxable = true, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 4, Name = "Phone Allowance", Code = "PA", Type = "Allowance", IsTaxable = true, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 5, Name = "Overtime Pay", Code = "OT", Type = "Allowance", IsTaxable = true, IsFixed = false, IsActive = true },
            new PayrollItem { Id = 6, Name = "Bonus", Code = "BONUS", Type = "Allowance", IsTaxable = true, IsFixed = false, IsActive = true },
            new PayrollItem { Id = 7, Name = "Commission", Code = "COMM", Type = "Allowance", IsTaxable = true, IsFixed = false, IsActive = true },
            new PayrollItem { Id = 8, Name = "EPF Deduction", Code = "EPF", Type = "Deduction", IsTaxable = false, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 9, Name = "SOCSO Deduction", Code = "SOCSO", Type = "Deduction", IsTaxable = false, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 10, Name = "Tax Deduction", Code = "TAX", Type = "Deduction", IsTaxable = false, IsFixed = true, IsActive = true },
            new PayrollItem { Id = 11, Name = "Advance Deduction", Code = "ADV", Type = "Deduction", IsTaxable = false, IsFixed = false, IsActive = true },
            new PayrollItem { Id = 12, Name = "Other Deduction", Code = "OD", Type = "Deduction", IsTaxable = false, IsFixed = false, IsActive = true }
        );

        modelBuilder.Entity<LeaveType>().HasData(
            new LeaveType { Id = 1, Name = "Annual Leave", Code = "AL", Description = "Paid annual leave", MaxDaysPerYear = 18, IsPaid = true, IsActive = true },
            new LeaveType { Id = 2, Name = "Sick Leave", Code = "SL", Description = "Paid sick leave", MaxDaysPerYear = 14, IsPaid = true, IsActive = true },
            new LeaveType { Id = 3, Name = "Casual Leave", Code = "CL", Description = "Casual leave", MaxDaysPerYear = 7, IsPaid = true, IsActive = true },
            new LeaveType { Id = 4, Name = "Maternity Leave", Code = "ML", Description = "Maternity leave", MaxDaysPerYear = 60, IsPaid = true, IsActive = true },
            new LeaveType { Id = 5, Name = "Paternity Leave", Code = "PL", Description = "Paternity leave", MaxDaysPerYear = 7, IsPaid = true, IsActive = true },
            new LeaveType { Id = 6, Name = "Unpaid Leave", Code = "UL", Description = "Unpaid leave", MaxDaysPerYear = 30, IsPaid = false, IsActive = true }
        );

        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Username = "admin",
                Password = "admin123",
                FullName = "System Administrator",
                Email = "admin@payroll.com",
                Role = "Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            }
        );

        modelBuilder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Human Resources", Code = "HR", IsActive = true },
            new Department { Id = 2, Name = "Information Technology", Code = "IT", IsActive = true },
            new Department { Id = 3, Name = "Finance", Code = "FIN", IsActive = true },
            new Department { Id = 4, Name = "Marketing", Code = "MKT", IsActive = true },
            new Department { Id = 5, Name = "Operations", Code = "OPS", IsActive = true }
        );

        modelBuilder.Entity<Position>().HasData(
            new Position { Id = 1, Name = "Manager", Code = "MGR", DepartmentId = null, IsActive = true },
            new Position { Id = 2, Name = "Senior Officer", Code = "SO", DepartmentId = null, IsActive = true },
            new Position { Id = 3, Name = "Officer", Code = "OFF", DepartmentId = null, IsActive = true },
            new Position { Id = 4, Name = "Junior Officer", Code = "JO", DepartmentId = null, IsActive = true },
            new Position { Id = 5, Name = "Intern", Code = "INT", DepartmentId = null, IsActive = true }
        );
    }
}
