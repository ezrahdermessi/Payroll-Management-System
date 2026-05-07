using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PayrollMS.Models;

public class Employee
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string EmployeeNo { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? LastName { get; set; }

    [MaxLength(100)]
    public string? OtherNames { get; set; }

    [Required]
    [MaxLength(150)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(20)]
    public string? ICNo { get; set; }

    [MaxLength(20)]
    public string? PassportNo { get; set; }

    public DateTime DateOfBirth { get; set; }

    [MaxLength(10)]
    public string Gender { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(50)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    [MaxLength(100)]
    public string? Nationality { get; set; }

    [MaxLength(50)]
    public string? BankName { get; set; }

    [MaxLength(50)]
    public string? BankAccountNo { get; set; }

    [MaxLength(50)]
    public string? BankAccountName { get; set; }

    public DateTime JoinDate { get; set; }

    [MaxLength(50)]
    public string? Department { get; set; }

    [MaxLength(100)]
    public string? Position { get; set; }

    [MaxLength(50)]
    public string? EmploymentType { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasicSalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HourlyRate { get; set; }

    [MaxLength(50)]
    public string? TaxFileNo { get; set; }

    [MaxLength(50)]
    public string? EpfNo { get; set; }

    [MaxLength(50)]
    public string? SocsoNo { get; set; }

    [MaxLength(10)]
    public string Status { get; set; } = "Active";

    public string? ProfileImage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
    public virtual ICollection<PayrollRunDetail> PayrollRunDetails { get; set; } = new List<PayrollRunDetail>();
    public virtual ICollection<EmployeePayrollItem> EmployeePayrollItems { get; set; } = new List<EmployeePayrollItem>();
    public virtual ICollection<SalaryAdvance> SalaryAdvances { get; set; } = new List<SalaryAdvance>();
}

public class PayrollItem
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    public bool IsTaxable { get; set; }

    public bool IsFixed { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<EmployeePayrollItem> EmployeeItems { get; set; } = new List<EmployeePayrollItem>();
}

public class EmployeePayrollItem
{
    [Key]
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public int PayrollItemId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public DateTime EffectiveDate { get; set; }

    public bool IsActive { get; set; } = true;

    [ForeignKey("EmployeeId")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("PayrollItemId")]
    public virtual PayrollItem? PayrollItem { get; set; }
}

public class PayrollRun
{
    [Key]
    public int Id { get; set; }

    [MaxLength(100)]
    public string RunNo { get; set; } = string.Empty;

    public DateTime PayPeriodStart { get; set; }

    public DateTime PayPeriodEnd { get; set; }

    public DateTime PayDate { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Draft";

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int TotalEmployees { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalGrossPay { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalDeductions { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalNetPay { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<PayrollRunDetail> PayrollRunDetails { get; set; } = new List<PayrollRunDetail>();
}

public class PayrollRunDetail
{
    [Key]
    public int Id { get; set; }

    public int PayrollRunId { get; set; }
    public int EmployeeId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasicSalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAllowances { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalDeductions { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OvertimeAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BonusAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal GrossPay { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxDeduction { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal EpfDeduction { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal SocsoDeduction { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OtherDeductions { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal NetPay { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("PayrollRunId")]
    public virtual PayrollRun? PayrollRun { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual Employee? Employee { get; set; }

    public virtual ICollection<PayrollItemDetail> PayrollItemDetails { get; set; } = new List<PayrollItemDetail>();
}

public class PayrollItemDetail
{
    [Key]
    public int Id { get; set; }

    public int PayrollRunDetailId { get; set; }
    public int PayrollItemId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [MaxLength(20)]
    public string Type { get; set; } = string.Empty;

    [ForeignKey("PayrollRunDetailId")]
    public virtual PayrollRunDetail? PayrollRunDetail { get; set; }

    [ForeignKey("PayrollItemId")]
    public virtual PayrollItem? PayrollItem { get; set; }
}

public class LeaveType
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int MaxDaysPerYear { get; set; }

    public bool IsPaid { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
}

public class LeaveRequest
{
    [Key]
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public int LeaveTypeId { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public int TotalDays { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    [MaxLength(500)]
    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ApprovedAt { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("LeaveTypeId")]
    public virtual LeaveType? LeaveType { get; set; }
}

public class Company
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? RegistrationNo { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(50)]
    public string? State { get; set; }

    [MaxLength(20)]
    public string? ZipCode { get; set; }

    [MaxLength(50)]
    public string? Country { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(100)]
    public string? Website { get; set; }

    [MaxLength(50)]
    public string? TaxFileNo { get; set; }

    [MaxLength(50)]
    public string? EpfNo { get; set; }

    [MaxLength(50)]
    public string? SocsoNo { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal EpfEmployeeRate { get; set; } = 11.0m;

    [Column(TypeName = "decimal(5,2)")]
    public decimal EpfEmployerRate { get; set; } = 13.0m;

    [Column(TypeName = "decimal(5,2)")]
    public decimal SocsoEmployeeRate { get; set; } = 0.5m;

    [Column(TypeName = "decimal(5,2)")]
    public decimal SocsoEmployerRate { get; set; } = 1.75m;

    public string? Logo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }
}

public class Department
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Position
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    public int? DepartmentId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("DepartmentId")]
    public virtual Department? Department { get; set; }
}

public class User
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Password { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Role { get; set; } = "Employee";

    public int? EmployeeId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SalaryAdvance
{
    [Key]
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }

    public DateTime RequestDate { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "Pending";

    public int? ApprovedBy { get; set; }

    public DateTime? ApprovedDate { get; set; }

    public int InstallmentMonths { get; set; } = 1;

    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlyDeduction { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalDeducted { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("ApprovedBy")]
    public virtual User? Approver { get; set; }
}
