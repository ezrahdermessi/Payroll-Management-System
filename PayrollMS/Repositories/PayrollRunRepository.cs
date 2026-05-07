using Microsoft.EntityFrameworkCore;
using PayrollMS.Data;
using PayrollMS.Models;

namespace PayrollMS.Repositories;

public class PayrollRunRepository : Repository<PayrollRun>, IPayrollRunRepository
{
    public PayrollRunRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<PayrollRun>> GetByStatusAsync(string status)
    {
        return await _dbSet
            .Where(p => p.Status == status)
            .OrderByDescending(p => p.PayDate)
            .ToListAsync();
    }

    public async Task<PayrollRun?> GetWithDetailsAsync(int id)
    {
        return await _dbSet
            .Include(p => p.PayrollRunDetails)
            .ThenInclude(d => d.Employee)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<PayrollRun?> GetLatestAsync()
    {
        return await _dbSet
            .OrderByDescending(p => p.PayDate)
            .FirstOrDefaultAsync();
    }
}
