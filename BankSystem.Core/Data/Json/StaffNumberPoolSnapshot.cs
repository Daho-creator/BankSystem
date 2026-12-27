using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Models;

namespace BankSystem.Data.Json;

public sealed class StaffNumberPoolSnapshot
{
    public List<StaffNumberEntrySnapshot> Entries { get; set; } = [];
}

public sealed class StaffNumberEntrySnapshot
{
    public string Number { get; set; } = "";
    public StaffRole Role { get; set; }
    public bool IsUsed { get; set; }
    public DateTime IssuedAt { get; set; }
    public string? IssuedByAdministratorId { get; set; }
    public string? UsedByStaffId { get; set; }
}
