using PayrollMS.Models;

namespace PayrollMS.Repositories;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IEnumerable<Employee>> GetActiveEmployeesAsync();
    Task<Employee?> GetByEmailAsync(string email);
    Task<Employee?> GetByEmployeeNoAsync(string employeeNo);
    Task<IEnumerable<Employee>> SearchAsync(string searchString, string? department, string? status);
    Task<IEnumerable<Employee>> GetRecentAsync(int count);
}
