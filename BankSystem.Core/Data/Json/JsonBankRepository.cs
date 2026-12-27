using System.Text.Json;
using System.Text.Json.Serialization;
using BankSystem.Services;

namespace BankSystem.Data.Json;

public sealed class JsonBankRepository : IBankRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly string _filePath;
    private readonly object _gate = new();

    public JsonBankRepository(string filePath)
    {
        _filePath = filePath;
    }

    public BankStore Load()
    {
        lock (_gate)
        {
            if (!File.Exists(_filePath))
            {
                return new BankStore();
            }

            var json = File.ReadAllText(_filePath);
            var snapshot = JsonSerializer.Deserialize<BankSnapshot>(json, SerializerOptions)
                ?? new BankSnapshot();
            return BankSnapshotMapper.FromSnapshot(snapshot);
        }
    }

    public void Save(BankStore store)
    {
        lock (_gate)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var snapshot = BankSnapshotMapper.ToSnapshot(store);
            var json = JsonSerializer.Serialize(snapshot, SerializerOptions);
            File.WriteAllText(_filePath, json);
        }
    }
}
