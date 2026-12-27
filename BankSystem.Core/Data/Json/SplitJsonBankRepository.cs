using System.Text.Json;
using System.Text.Json.Serialization;
using BankSystem.Models;
using BankSystem.Services;

namespace BankSystem.Data.Json;

public sealed class SplitJsonBankRepository : IBankRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private const string ClientsFile = "clients.json";
    private const string ManagersFile = "managers.json";
    private const string AdministratorsFile = "administrators.json";
    private const string StaffNumberPoolFile = "staff-number-pool.json";
    private const string LegacyFile = "banksystem.json";

    private readonly string _dataDirectory;
    private readonly string? _legacyFilePath;
    private readonly object _gate = new();

    public SplitJsonBankRepository(string dataDirectory, string? legacyFilePath = null)
    {
        _dataDirectory = dataDirectory;
        _legacyFilePath = legacyFilePath;
    }

    public BankStore Load()
    {
        lock (_gate)
        {
            Directory.CreateDirectory(_dataDirectory);

            if (HasSplitData())
            {
                return LoadSplit();
            }

            var legacyPath = ResolveLegacyPath();
            if (legacyPath is not null && File.Exists(legacyPath))
            {
                var migrated = LoadLegacy(legacyPath);
                SaveSplit(migrated);
                return migrated;
            }

            var empty = CreateEmptyStore();
            SaveSplit(empty);
            return empty;
        }
    }

    public void Save(BankStore store)
    {
        lock (_gate)
        {
            SaveSplit(store);
        }
    }

    private bool HasSplitData() =>
        File.Exists(GetPath(ClientsFile))
        || File.Exists(GetPath(ManagersFile))
        || File.Exists(GetPath(AdministratorsFile))
        || File.Exists(GetPath(StaffNumberPoolFile));

    private string GetPath(string fileName) => Path.Combine(_dataDirectory, fileName);

    private string? ResolveLegacyPath()
    {
        if (_legacyFilePath is not null && File.Exists(_legacyFilePath))
        {
            return _legacyFilePath;
        }

        var inDataDir = GetPath(LegacyFile);
        return File.Exists(inDataDir) ? inDataDir : null;
    }

    private BankStore LoadSplit()
    {
        var clients = ReadList<ClientSnapshot>(ClientsFile);
        var managers = ReadList<StaffSnapshot>(ManagersFile);
        var administrators = ReadList<StaffSnapshot>(AdministratorsFile);
        var pool = ReadPool();

        var snapshot = new BankSnapshot
        {
            Clients = clients,
            Managers = managers,
            Administrators = administrators
        };

        var store = BankSnapshotMapper.FromSnapshot(snapshot);
        store.StaffNumberPool = pool;
        EnsureBootstrapPool(store);
        return store;
    }

    private void SaveSplit(BankStore store)
    {
        Directory.CreateDirectory(_dataDirectory);
        var snapshot = BankSnapshotMapper.ToSnapshot(store);

        Write(ClientsFile, snapshot.Clients);
        Write(ManagersFile, snapshot.Managers);
        Write(AdministratorsFile, snapshot.Administrators);
        WritePool(store.StaffNumberPool);
    }

    private BankStore LoadLegacy(string legacyPath)
    {
        var json = File.ReadAllText(legacyPath);
        var snapshot = JsonSerializer.Deserialize<BankSnapshot>(json, SerializerOptions)
            ?? new BankSnapshot();
        var store = BankSnapshotMapper.FromSnapshot(snapshot);
        store.StaffNumberPool = CreateBootstrapPool();
        return store;
    }

    private static BankStore CreateEmptyStore()
    {
        var store = new BankStore();
        EnsureBootstrapPool(store);
        return store;
    }

    private static void EnsureBootstrapPool(BankStore store)
    {
        if (store.StaffNumberPool.Count > 0)
        {
            return;
        }

        store.StaffNumberPool.AddRange(CreateBootstrapPool());
    }

    private static List<StaffNumberEntry> CreateBootstrapPool() =>
    [
        new StaffNumberEntry
        {
            Number = "A-1",
            Role = StaffRole.Administrator,
            IsUsed = false,
            IssuedAt = DateTime.UtcNow
        }
    ];

    private List<T> ReadList<T>(string fileName)
    {
        var path = GetPath(fileName);
        if (!File.Exists(path))
        {
            return [];
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<T>>(json, SerializerOptions) ?? [];
    }

    private List<StaffNumberEntry> ReadPool()
    {
        var path = GetPath(StaffNumberPoolFile);
        if (!File.Exists(path))
        {
            return [];
        }

        var json = File.ReadAllText(path);
        var snapshot = JsonSerializer.Deserialize<StaffNumberPoolSnapshot>(json, SerializerOptions);
        return snapshot?.Entries.Select(FromPoolSnapshot).ToList() ?? [];
    }

    private void Write<T>(string fileName, T value)
    {
        var path = GetPath(fileName);
        var json = JsonSerializer.Serialize(value, SerializerOptions);
        File.WriteAllText(path, json);
    }

    private void WritePool(List<StaffNumberEntry> pool)
    {
        var snapshot = new StaffNumberPoolSnapshot
        {
            Entries = pool.Select(ToPoolSnapshot).ToList()
        };
        Write(StaffNumberPoolFile, snapshot);
    }

    private static StaffNumberEntrySnapshot ToPoolSnapshot(StaffNumberEntry entry) => new()
    {
        Number = entry.Number,
        Role = entry.Role,
        IsUsed = entry.IsUsed,
        IssuedAt = entry.IssuedAt,
        IssuedByAdministratorId = entry.IssuedByAdministratorId,
        UsedByStaffId = entry.UsedByStaffId
    };

    private static StaffNumberEntry FromPoolSnapshot(StaffNumberEntrySnapshot snapshot) => new()
    {
        Number = snapshot.Number,
        Role = snapshot.Role,
        IsUsed = snapshot.IsUsed,
        IssuedAt = snapshot.IssuedAt,
        IssuedByAdministratorId = snapshot.IssuedByAdministratorId,
        UsedByStaffId = snapshot.UsedByStaffId
    };
}
