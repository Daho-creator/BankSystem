using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public sealed class StaffNumberEntry
{
    public string Number { get; set; } = "";
    public StaffRole Role { get; set; }
    public bool IsUsed { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? IssuedByAdministratorId { get; set; }
    public string? UsedByStaffId { get; set; }
}
