using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Configuration;

/// <summary>Максимальные длины полей регистрации (UI и серверная валидация).</summary>
public static class RegistrationFieldLimits
{
    public const int FullName = 100;
    public const int Phone = 11;
    public const int Email = 100;
    public const int Passport = 11;
    public const int StaffNumber = 10;
    public const int LoginId = 30;
}
