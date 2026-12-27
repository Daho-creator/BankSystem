using BankSystem.Data;
using BankSystem.Models;

namespace BankSystem.Services;

public sealed class RegistrationService
{
    private readonly IBankRepository _repository;

    public RegistrationService(IBankRepository repository)
    {
        _repository = repository;
    }

    public Client RegisterClient(string fullName, string phone, string email, string passportData)
    {
        var store = _repository.Load();
        var client = new Client(fullName, phone, email, passportData);

        if (store.Clients.Any(c => c.GetPassportData().Equals(client.GetPassportData(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Клиент с таким паспортом уже зарегистрирован.");
        }

        store.Clients.Add(client);
        _repository.Save(store);
        return client;
    }

    public StaffMember RegisterStaff(
        StaffRole role,
        string fullName,
        string phone,
        string email,
        string staffNumber)
    {
        var store = _repository.Load();

        StaffMember staff = role switch
        {
            StaffRole.Manager => new Manager(fullName, phone, email, staffNumber),
            StaffRole.Administrator => new Administrator(fullName, phone, email, staffNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Неизвестная роль сотрудника.")
        };

        if (store.Managers.Any(m => m.StaffNumber.Equals(staff.StaffNumber, StringComparison.OrdinalIgnoreCase))
            || store.Administrators.Any(a => a.StaffNumber.Equals(staff.StaffNumber, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Сотрудник с таким табельным номером уже существует.");
        }

        var poolEntry = store.StaffNumberPool.SingleOrDefault(
            e => e.Number.Equals(staff.StaffNumber, StringComparison.OrdinalIgnoreCase));
        if (poolEntry is null)
        {
            throw new InvalidOperationException("Табельный номер не выдан администратором банка.");
        }

        if (poolEntry.Role != role)
        {
            throw new InvalidOperationException("Табельный номер не соответствует выбранной роли.");
        }

        if (poolEntry.IsUsed)
        {
            throw new InvalidOperationException("Табельный номер уже использован.");
        }

        if (!StaffMember.MatchesRole(staff.StaffNumber, role))
        {
            throw new InvalidOperationException("Формат табельного номера не соответствует роли.");
        }

        switch (role)
        {
            case StaffRole.Manager:
                store.Managers.Add((Manager)staff);
                break;
            case StaffRole.Administrator:
                store.Administrators.Add((Administrator)staff);
                break;
        }

        poolEntry.IsUsed = true;
        poolEntry.UsedByStaffId = staff.Id;

        _repository.Save(store);
        return staff;
    }
}
