using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using BankSystem.Configuration;

namespace BankSystem.Models;

public abstract class StaffMember : Person
{
    private static readonly Regex StaffNumberPattern = new(@"^(M|A)-\d+$", RegexOptions.Compiled);

    public string StaffNumber { get; protected set; } = string.Empty;
    public abstract StaffRole Role { get; }

    protected StaffMember()
    {
    }

    protected StaffMember(string fullName, string phone, string email, string staffNumber)
        : base(fullName, phone, email)
    {
        StaffNumber = ValidateStaffNumber(staffNumber);
    }

    public static string GetStaffNumberPrefix(StaffRole role) =>
        role switch
        {
            StaffRole.Manager => "M",
            StaffRole.Administrator => "A",
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

    protected static string ValidateStaffNumber(string? value)
    {
        var trimmed = RequireText(value, "Табельный номер").ToUpperInvariant();
        if (trimmed.Length > RegistrationFieldLimits.StaffNumber)
        {
            throw new InvalidOperationException(
                $"Табельный номер: не более {RegistrationFieldLimits.StaffNumber} символов.");
        }

        if (!StaffNumberPattern.IsMatch(trimmed))
        {
            throw new InvalidOperationException(
                "Табельный номер: формат M-1 для менеджера или A-1 для администратора.");
        }

        return trimmed;
    }

    public static bool MatchesRole(string staffNumber, StaffRole role)
    {
        var normalized = staffNumber.Trim().ToUpperInvariant();
        var expectedPrefix = GetStaffNumberPrefix(role);
        return normalized.StartsWith($"{expectedPrefix}-", StringComparison.Ordinal);
    }
}
