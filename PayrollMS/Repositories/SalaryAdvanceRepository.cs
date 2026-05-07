using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Repositories;

public class SalaryAdvanceRepository : Repository<SalaryAdvance>, ISalaryAdvanceRepository
{
    public SalaryAdvanceRepository(ApplicationDbContext context) : base(context)
    {
    }

    public override async Task<SalaryAdvance?> GetByIdAsync(int id)
    {
        return await _dbSet
            .Include(s => s.Employee)
            .Include(s => s.Approver)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<IEnumerable<SalaryAdvance>> GetByEmployeeAsync(int employeeId)
    {
        return await _dbSet
            .Where(s => s.EmployeeId == employeeId)
            .OrderByDescending(s => s.RequestDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<SalaryAdvance>> GetByStatusAsync(string status)
    {
        return await _dbSet
            .Include(s => s.Employee)
            .Include(s => s.Approver)
            .Where(s => s.Status == status)
            .OrderByDescending(s => s.RequestDate)
            .ToListAsync();
    }

    public async Task<SalaryAdvance?> GetActiveAdvanceAsync(int employeeId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(s =>
                s.EmployeeId == employeeId &&
                s.Status == "Approved" &&
                s.TotalDeducted < s.Amount);
    }

    public async Task<SalaryAdvance?> GetPendingAdvanceAsync(int employeeId)
    {
        return await _dbSet
            .FirstOrDefaultAsync(s =>
                s.EmployeeId == employeeId &&
                s.Status == "Pending");
    }
}
