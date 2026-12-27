using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace BankSystem.Models;

public abstract class Entity
{
    public string Id { get; protected set; }
    public DateTime CreatedAt { get; protected set; }

    protected Entity()
    {
        CreatedAt = DateTime.UtcNow;
        Id = GenerateId();
    }

    public string GetId() => Id;

    public DateTime GetCreatedAt() => CreatedAt;

    internal void RestoreIdentity(string id, DateTime createdAt)
    {
        Id = id;
        CreatedAt = createdAt;
    }

    private string GenerateId()
    {
        var key = GetType().Name;
        var suffix = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        return $"{key.ToUpperInvariant()}-{suffix}";
    }
}
