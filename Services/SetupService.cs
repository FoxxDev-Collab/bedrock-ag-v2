using System.Text.Json;
using Compliance_Tracker.Models;

namespace Compliance_Tracker.Services;

public interface ISetupService
{
    SetupStatus GetStatus();
    void SaveStatus(SetupStatus status);
    void SaveConnectionString(string connectionString, string provider);
    string? GetConnectionString();
    string GetProvider();
    bool IsSetupComplete();
    void MarkSetupComplete();
    void ResetSetup();
    void ClearSetup();
}

public class SetupService : ISetupService
{
    private readonly string _setupFilePath;
    private readonly string _connectionStringFilePath;
    private SetupStatus? _cachedStatus;

    public SetupService(IWebHostEnvironment environment)
    {
        var dataPath = Path.Combine(environment.ContentRootPath, "App_Data");
        Directory.CreateDirectory(dataPath);
        _setupFilePath = Path.Combine(dataPath, "setup.json");
        _connectionStringFilePath = Path.Combine(dataPath, "connection.json");
    }

    public SetupStatus GetStatus()
    {
        if (_cachedStatus != null)
        {
            return _cachedStatus;
        }

        if (!File.Exists(_setupFilePath))
        {
            return new SetupStatus();
        }

        try
        {
            var json = File.ReadAllText(_setupFilePath);
            _cachedStatus = JsonSerializer.Deserialize<SetupStatus>(json) ?? new SetupStatus();
            return _cachedStatus;
        }
        catch
        {
            return new SetupStatus();
        }
    }

    public void SaveStatus(SetupStatus status)
    {
        var json = JsonSerializer.Serialize(status, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_setupFilePath, json);
        _cachedStatus = status;
    }

    public void SaveConnectionString(string connectionString, string provider)
    {
        var data = new { ConnectionString = connectionString, Provider = provider };
        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_connectionStringFilePath, json);

        var status = GetStatus();
        status.ConnectionString = connectionString;
        status.Provider = provider;
        status.DatabaseConfigured = true;
        SaveStatus(status);
    }

    public string? GetConnectionString()
    {
        if (!File.Exists(_connectionStringFilePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(_connectionStringFilePath);
            var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("ConnectionString").GetString();
        }
        catch
        {
            return null;
        }
    }

    public string GetProvider()
    {
        if (!File.Exists(_connectionStringFilePath))
        {
            return "SQLite";
        }

        try
        {
            var json = File.ReadAllText(_connectionStringFilePath);
            var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("Provider", out var providerElement))
            {
                return providerElement.GetString() ?? "SQLite";
            }
            return "SQLite";
        }
        catch
        {
            return "SQLite";
        }
    }

    public bool IsSetupComplete()
    {
        return GetStatus().IsComplete;
    }

    public void MarkSetupComplete()
    {
        var status = GetStatus();
        status.IsComplete = true;
        SaveStatus(status);
    }

    public void ResetSetup()
    {
        if (File.Exists(_setupFilePath))
        {
            File.Delete(_setupFilePath);
        }
        if (File.Exists(_connectionStringFilePath))
        {
            File.Delete(_connectionStringFilePath);
        }
        _cachedStatus = null;
    }

    public void ClearSetup() => ResetSetup();
}
