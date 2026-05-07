using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Repositories;

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public override async Task<Employee?> GetByIdAsync(int id)
    {
        return await _dbSet
            .Include(e => e.EmployeePayrollItems)
            .ThenInclude(epi => epi.PayrollItem)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<IEnumerable<Employee>> GetActiveEmployeesAsync()
    {
        return await _dbSet
            .Where(e => e.Status == "Active")
            .ToListAsync();
    }

    public async Task<Employee?> GetByEmailAsync(string email)
    {
        return await _dbSet.FirstOrDefaultAsync(e => e.Email == email);
    }

    public async Task<Employee?> GetByEmployeeNoAsync(string employeeNo)
    {
        return await _dbSet.FirstOrDefaultAsync(e => e.EmployeeNo == employeeNo);
    }

    public async Task<IEnumerable<Employee>> SearchAsync(string searchString, string? department, string? status)
    {
        var query = _dbSet.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
        {
            query = query.Where(e =>
                e.EmployeeNo.Contains(searchString) ||
                e.FirstName.Contains(searchString) ||
                e.LastName.Contains(searchString) ||
                e.Email.Contains(searchString));
        }

        if (!string.IsNullOrEmpty(department))
        {
            query = query.Where(e => e.Department == department);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(e => e.Status == status);
        }

        return await query.ToListAsync();
    }

    public async Task<IEnumerable<Employee>> GetRecentAsync(int count)
    {
        return await _dbSet
            .OrderByDescending(e => e.CreatedAt)
            .Take(count)
            .ToListAsync();
    }
}
