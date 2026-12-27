using BankSystem.Data;

namespace BankSystem.Services;

public interface IBankRepository
{
    BankStore Load();
    void Save(BankStore store);
}
