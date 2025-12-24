using System.Collections.Concurrent;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for tracking the progress of file imports
/// </summary>
public class ImportProgressService
{
    private readonly ConcurrentDictionary<string, ImportProgress> _progressData = new();

    /// <summary>
    /// Create a new import progress tracker
    /// </summary>
    public string CreateProgress(int totalFiles)
    {
        var progressId = Guid.NewGuid().ToString();
        _progressData[progressId] = new ImportProgress
        {
            ProgressId = progressId,
            TotalFiles = totalFiles,
            CurrentFile = 0,
            ProcessedFiles = 0,
            SuccessCount = 0,
            ErrorCount = 0,
            Status = "Initializing...",
            IsComplete = false,
            StartTime = DateTime.UtcNow
        };
        return progressId;
    }

    /// <summary>
    /// Update progress for a specific import
    /// </summary>
    public void UpdateProgress(string progressId, int currentFile, int processedFiles, int successCount, int errorCount, string status)
    {
        if (_progressData.TryGetValue(progressId, out var progress))
        {
            progress.CurrentFile = currentFile;
            progress.ProcessedFiles = processedFiles;
            progress.SuccessCount = successCount;
            progress.ErrorCount = errorCount;
            progress.Status = status;
            progress.LastUpdated = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Mark an import as complete
    /// </summary>
    public void CompleteProgress(string progressId, bool success, string finalMessage)
    {
        if (_progressData.TryGetValue(progressId, out var progress))
        {
            progress.IsComplete = true;
            progress.Status = finalMessage;
            progress.CompletedTime = DateTime.UtcNow;
        }
    }

    /// <summary>
    /// Get progress for a specific import
    /// </summary>
    public ImportProgress? GetProgress(string progressId)
    {
        _progressData.TryGetValue(progressId, out var progress);
        return progress;
    }

    /// <summary>
    /// Clean up old progress entries (older than 1 hour)
    /// </summary>
    public void CleanupOldProgress()
    {
        var cutoffTime = DateTime.UtcNow.AddHours(-1);
        var oldKeys = _progressData
            .Where(kvp => kvp.Value.StartTime < cutoffTime && kvp.Value.IsComplete)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in oldKeys)
        {
            _progressData.TryRemove(key, out _);
        }
    }
}

/// <summary>
/// Progress data for an import operation
/// </summary>
public class ImportProgress
{
    public string ProgressId { get; set; } = string.Empty;
    public int TotalFiles { get; set; }
    public int CurrentFile { get; set; }
    public int ProcessedFiles { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? CompletedTime { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    public double ProgressPercentage
    {
        get
        {
            if (TotalFiles == 0) return 0;
            return Math.Round((double)ProcessedFiles / TotalFiles * 100, 1);
        }
    }

    public TimeSpan ElapsedTime
    {
        get
        {
            var endTime = CompletedTime ?? DateTime.UtcNow;
            return endTime - StartTime;
        }
    }
}
