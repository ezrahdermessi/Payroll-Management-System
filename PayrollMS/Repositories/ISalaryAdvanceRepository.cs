using PayrollMS.Models;

namespace PayrollMS.Repositories;

public interface ISalaryAdvanceRepository : IRepository<SalaryAdvance>
{
    Task<IEnumerable<SalaryAdvance>> GetByEmployeeAsync(int employeeId);
    Task<IEnumerable<SalaryAdvance>> GetByStatusAsync(string status);
    Task<SalaryAdvance?> GetActiveAdvanceAsync(int employeeId);
    Task<SalaryAdvance?> GetPendingAdvanceAsync(int employeeId);
}
