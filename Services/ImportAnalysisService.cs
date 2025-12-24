using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for analyzing imports and determining protection status.
/// Checks for active STPs and POAMs that protect rules from being overwritten.
/// </summary>
public class ImportAnalysisService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ImportAnalysisService> _logger;

    public ImportAnalysisService(ApplicationDbContext context, ILogger<ImportAnalysisService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Analyze a list of STIG library items for protection status.
    /// Returns detailed information about which rules are protected and why.
    /// </summary>
    public async Task<ImportAnalysisResult> AnalyzeImportAsync(
        List<STIGLibrary> stigItems,
        string? analyzedBy = null)
    {
        var result = new ImportAnalysisResult
        {
            TotalRules = stigItems.Count,
            AnalyzedBy = analyzedBy,
            AnalyzedDate = DateTime.UtcNow
        };

        if (!stigItems.Any())
        {
            return result;
        }

        // Get all VulnIds from the import
        var vulnIds = stigItems
            .Select(s => s.VulnId)
            .Where(v => !string.IsNullOrEmpty(v))
            .Distinct()
            .ToList();

        // Batch query for active STPs
        var activeSTPs = await GetActiveSTPs(vulnIds);

        // Batch query for active POAMs
        var activePOAMs = await GetActivePOAMs(vulnIds);

        // Check which rules already exist in STIGLibrary
        var existingVulnIds = await _context.STIGLibrary
            .Where(s => vulnIds.Contains(s.VulnId))
            .Select(s => s.VulnId)
            .Distinct()
            .ToListAsync();

        var existingVulnIdSet = new HashSet<string>(existingVulnIds);

        // Analyze each item
        foreach (var item in stigItems)
        {
            if (string.IsNullOrEmpty(item.VulnId))
                continue;

            var isNew = !existingVulnIdSet.Contains(item.VulnId);
            if (isNew)
            {
                result.NewRules++;
                continue;
            }

            // Check STP protection
            var stpList = activeSTPs.TryGetValue(item.VulnId, out var stps) ? stps : new List<STPProtectionInfo>();
            var hasSTP = stpList.Any();

            // Check POAM protection
            var poamList = activePOAMs.TryGetValue(item.VulnId, out var poams) ? poams : new List<POAMProtectionInfo>();
            var hasPOAM = poamList.Any();

            if (hasSTP || hasPOAM)
            {
                result.ProtectedRules++;

                if (hasSTP) result.RulesWithActiveSTP++;
                if (hasPOAM) result.RulesWithActivePOAM++;

                var protectionInfo = new RuleProtectionInfo
                {
                    VulnId = item.VulnId,
                    RuleId = item.RuleId,
                    RuleTitle = item.RuleTitle,
                    Severity = item.Severity,
                    BenchmarkId = item.BenchmarkId,
                    HasActiveSTP = hasSTP,
                    STPs = stpList,
                    HasActivePOAM = hasPOAM,
                    POAMNumbers = poamList.Select(p => p.POAMNumber).ToList(),
                    ProtectionReason = BuildProtectionReason(hasSTP, hasPOAM, stpList, poamList)
                };

                result.ProtectedItems.Add(protectionInfo);
            }
            else
            {
                result.SafeToUpdateRules++;
            }
        }

        _logger.LogInformation(
            "Import analysis complete: {Total} rules, {Protected} protected ({STP} STP, {POAM} POAM), {New} new, {Safe} safe to update",
            result.TotalRules, result.ProtectedRules, result.RulesWithActiveSTP,
            result.RulesWithActivePOAM, result.NewRules, result.SafeToUpdateRules);

        return result;
    }

    /// <summary>
    /// Get protection status for a single VulnId.
    /// </summary>
    public async Task<RuleProtectionInfo> GetProtectionStatusAsync(string vulnId)
    {
        var result = new RuleProtectionInfo { VulnId = vulnId };

        if (string.IsNullOrEmpty(vulnId))
            return result;

        // Check STP protection
        var stps = await GetActiveSTPs(new List<string> { vulnId });
        if (stps.TryGetValue(vulnId, out var stpList) && stpList.Any())
        {
            result.HasActiveSTP = true;
            result.STPs = stpList;
        }

        // Check POAM protection
        var poams = await GetActivePOAMs(new List<string> { vulnId });
        if (poams.TryGetValue(vulnId, out var poamList) && poamList.Any())
        {
            result.HasActivePOAM = true;
            result.POAMNumbers = poamList.Select(p => p.POAMNumber).ToList();
        }

        result.ProtectionReason = BuildProtectionReason(
            result.HasActiveSTP, result.HasActivePOAM,
            result.STPs, poamList ?? new List<POAMProtectionInfo>());

        return result;
    }

    /// <summary>
    /// Check if a VulnId is protected by any active STP or POAM.
    /// Fast check without full details.
    /// </summary>
    public async Task<bool> IsProtectedAsync(string vulnId)
    {
        if (string.IsNullOrEmpty(vulnId))
            return false;

        // Check STP first (primary protection)
        var hasActiveSTP = await _context.STPTestCases
            .Include(tc => tc.STP)
            .AnyAsync(tc =>
                tc.VulnId == vulnId &&
                tc.STP != null &&
                tc.STP.Status != "Done" &&
                tc.TestStatus != "Done");

        if (hasActiveSTP)
            return true;

        // Check POAM (secondary protection)
        var hasActivePOAM = await _context.POAMVulnerabilities
            .Include(pv => pv.POAM)
            .AnyAsync(pv =>
                pv.VulnId == vulnId &&
                pv.POAM != null &&
                pv.POAM.Status != "Done");

        return hasActivePOAM;
    }

    /// <summary>
    /// Batch check protection status for multiple VulnIds.
    /// Returns set of protected VulnIds.
    /// </summary>
    public async Task<HashSet<string>> GetProtectedVulnIdsAsync(IEnumerable<string> vulnIds)
    {
        var vulnIdList = vulnIds.Where(v => !string.IsNullOrEmpty(v)).Distinct().ToList();
        if (!vulnIdList.Any())
            return new HashSet<string>();

        // Get VulnIds with active STPs
        var stpProtected = await _context.STPTestCases
            .Include(tc => tc.STP)
            .Where(tc =>
                vulnIdList.Contains(tc.VulnId) &&
                tc.STP != null &&
                tc.STP.Status != "Done" &&
                tc.TestStatus != "Done")
            .Select(tc => tc.VulnId)
            .Distinct()
            .ToListAsync();

        // Get VulnIds with active POAMs
        var poamProtected = await _context.POAMVulnerabilities
            .Include(pv => pv.POAM)
            .Where(pv =>
                vulnIdList.Contains(pv.VulnId) &&
                pv.POAM != null &&
                pv.POAM.Status != "Done")
            .Select(pv => pv.VulnId)
            .Distinct()
            .ToListAsync();

        // Combine both sets
        var protectedIds = new HashSet<string>(stpProtected);
        foreach (var id in poamProtected)
        {
            protectedIds.Add(id);
        }

        return protectedIds;
    }

    /// <summary>
    /// Get active STP test cases for the given VulnIds.
    /// </summary>
    private async Task<Dictionary<string, List<STPProtectionInfo>>> GetActiveSTPs(List<string> vulnIds)
    {
        var result = new Dictionary<string, List<STPProtectionInfo>>();

        var testCases = await _context.STPTestCases
            .Include(tc => tc.STP)
            .Include(tc => tc.POAM)
            .Where(tc =>
                vulnIds.Contains(tc.VulnId) &&
                tc.STP != null &&
                tc.STP.Status != "Done" &&
                tc.TestStatus != "Done")
            .Select(tc => new
            {
                tc.VulnId,
                tc.Id,
                tc.TestStatus,
                tc.AssignedTo,
                STPId = tc.STP!.Id,
                STPNumber = tc.STP.STPNumber,
                STPTitle = tc.STP.Title,
                LinkedPOAMNumber = tc.POAM != null ? tc.POAM.POAMNumber : null
            })
            .ToListAsync();

        foreach (var tc in testCases)
        {
            if (!result.ContainsKey(tc.VulnId))
            {
                result[tc.VulnId] = new List<STPProtectionInfo>();
            }

            result[tc.VulnId].Add(new STPProtectionInfo
            {
                STPId = tc.STPId,
                STPNumber = tc.STPNumber,
                STPTitle = tc.STPTitle,
                TestStatus = tc.TestStatus,
                AssignedTo = tc.AssignedTo,
                TestCaseId = tc.Id,
                LinkedPOAMNumber = tc.LinkedPOAMNumber
            });
        }

        return result;
    }

    /// <summary>
    /// Get active POAMs for the given VulnIds.
    /// </summary>
    private async Task<Dictionary<string, List<POAMProtectionInfo>>> GetActivePOAMs(List<string> vulnIds)
    {
        var result = new Dictionary<string, List<POAMProtectionInfo>>();

        var poamLinks = await _context.POAMVulnerabilities
            .Include(pv => pv.POAM)
            .Where(pv =>
                vulnIds.Contains(pv.VulnId) &&
                pv.POAM != null &&
                pv.POAM.Status != "Done")
            .Select(pv => new
            {
                pv.VulnId,
                POAMId = pv.POAM!.Id,
                POAMNumber = pv.POAM.POAMNumber,
                Title = pv.POAM.Title,
                Status = pv.POAM.Status,
                RiskLevel = pv.POAM.RiskLevel,
                DueDate = pv.POAM.ScheduledCompletionDate
            })
            .ToListAsync();

        foreach (var link in poamLinks)
        {
            if (!result.ContainsKey(link.VulnId))
            {
                result[link.VulnId] = new List<POAMProtectionInfo>();
            }

            // Avoid duplicates (same POAM linked multiple ways)
            if (!result[link.VulnId].Any(p => p.POAMId == link.POAMId))
            {
                result[link.VulnId].Add(new POAMProtectionInfo
                {
                    POAMId = link.POAMId,
                    POAMNumber = link.POAMNumber,
                    Title = link.Title,
                    Status = link.Status,
                    RiskLevel = link.RiskLevel,
                    DueDate = link.DueDate
                });
            }
        }

        return result;
    }

    /// <summary>
    /// Build a human-readable protection reason string.
    /// </summary>
    private string BuildProtectionReason(
        bool hasSTP, bool hasPOAM,
        List<STPProtectionInfo> stps,
        List<POAMProtectionInfo> poams)
    {
        var reasons = new List<string>();

        if (hasSTP && stps.Any())
        {
            var stpNumbers = stps.Select(s => s.STPNumber).Distinct().Take(3).ToList();
            var stpText = stpNumbers.Count == 1
                ? $"Active STP: {stpNumbers[0]}"
                : $"Active STPs: {string.Join(", ", stpNumbers)}{(stpNumbers.Count < stps.Count ? "..." : "")}";
            reasons.Add(stpText);
        }

        if (hasPOAM && poams.Any())
        {
            var poamNumbers = poams.Select(p => p.POAMNumber).Distinct().Take(3).ToList();
            var poamText = poamNumbers.Count == 1
                ? $"Active POAM: {poamNumbers[0]}"
                : $"Active POAMs: {string.Join(", ", poamNumbers)}{(poamNumbers.Count < poams.Count ? "..." : "")}";
            reasons.Add(poamText);
        }

        return reasons.Any() ? string.Join("; ", reasons) : "Unknown";
    }

    /// <summary>
    /// Log protection analysis to audit trail for compliance.
    /// </summary>
    public async Task LogProtectionAnalysisAsync(
        ImportAnalysisResult analysis,
        int scanHistoryId,
        string performedBy)
    {
        try
        {
            // Update the scan history with protection info
            var scanHistory = await _context.ScanImportHistory.FindAsync(scanHistoryId);
            if (scanHistory != null)
            {
                scanHistory.ProtectedRulesSkipped = analysis.ProtectedRules;
                scanHistory.SkipReasons = analysis.ProtectedItems.Any()
                    ? string.Join("; ", analysis.ProtectedItems.Take(10).Select(p => $"{p.VulnId}: {p.ProtectionReason}"))
                    : null;
                scanHistory.AdminOverrideUsed = analysis.AdminOverrideUsed;

                await _context.SaveChangesAsync();
            }

            _logger.LogInformation(
                "Protection analysis logged for scan history {ScanHistoryId}: {ProtectedCount} rules protected, override={Override}",
                scanHistoryId, analysis.ProtectedRules, analysis.AdminOverrideUsed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log protection analysis for scan history {ScanHistoryId}", scanHistoryId);
        }
    }
}
