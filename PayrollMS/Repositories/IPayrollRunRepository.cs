using PayrollMS.Models;

namespace PayrollMS.Repositories;

public interface IPayrollRunRepository : IRepository<PayrollRun>
{
    Task<IEnumerable<PayrollRun>> GetByStatusAsync(string status);
    Task<PayrollRun?> GetWithDetailsAsync(int id);
    Task<PayrollRun?> GetLatestAsync();
}
