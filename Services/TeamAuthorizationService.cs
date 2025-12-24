using Compliance_Tracker.Data;
using Compliance_Tracker.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Compliance_Tracker.Services;

/// <summary>
/// Service for handling team-based authorization checks.
/// Ensures users can only access teams they are members of (unless they are admins).
/// </summary>
public interface ITeamAuthorizationService
{
    /// <summary>
    /// Check if the current user is a member of the specified team.
    /// </summary>
    Task<bool> IsTeamMemberAsync(string userId, int teamId);

    /// <summary>
    /// Check if the current user is the team lead of the specified team.
    /// </summary>
    Task<bool> IsTeamLeadAsync(string userId, int teamId);

    /// <summary>
    /// Check if the current user can view the specified team (member, lead, or admin).
    /// </summary>
    Task<bool> CanViewTeamAsync(string userId, int teamId);

    /// <summary>
    /// Check if the current user can edit the specified team (lead or admin).
    /// </summary>
    Task<bool> CanEditTeamAsync(string userId, int teamId);

    /// <summary>
    /// Check if the current user can manage team members (lead or admin).
    /// </summary>
    Task<bool> CanManageTeamMembersAsync(string userId, int teamId);

    /// <summary>
    /// Check if the user is in the Admin role.
    /// </summary>
    Task<bool> IsAdminAsync(string userId);

    /// <summary>
    /// Get all team IDs the user is a member of.
    /// </summary>
    Task<List<int>> GetUserTeamIdsAsync(string userId);

    /// <summary>
    /// Get the user's role within a specific team.
    /// </summary>
    Task<string?> GetTeamRoleAsync(string userId, int teamId);
}

public class TeamAuthorizationService : ITeamAuthorizationService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TeamAuthorizationService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<bool> IsTeamMemberAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        return await _context.UserTeamMemberships
            .AnyAsync(m => m.UserId == userId && m.TeamId == teamId && m.IsActive);
    }

    public async Task<bool> IsTeamLeadAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        var team = await _context.Teams.FindAsync(teamId);
        return team != null && team.TeamLeadId == userId;
    }

    public async Task<bool> CanViewTeamAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        // Admins can view all teams
        if (await IsAdminAsync(userId))
            return true;

        // Team leads can view their team
        if (await IsTeamLeadAsync(userId, teamId))
            return true;

        // Team members can view their team
        return await IsTeamMemberAsync(userId, teamId);
    }

    public async Task<bool> CanEditTeamAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        // Admins can edit all teams
        if (await IsAdminAsync(userId))
            return true;

        // Only team leads can edit their team
        return await IsTeamLeadAsync(userId, teamId);
    }

    public async Task<bool> CanManageTeamMembersAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        // Admins can manage all team members
        if (await IsAdminAsync(userId))
            return true;

        // Only team leads can manage their team members
        return await IsTeamLeadAsync(userId, teamId);
    }

    public async Task<bool> IsAdminAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return false;

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return false;

        return await _userManager.IsInRoleAsync(user, "Admin");
    }

    public async Task<List<int>> GetUserTeamIdsAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId))
            return new List<int>();

        // If admin, return all active team IDs
        if (await IsAdminAsync(userId))
        {
            return await _context.Teams
                .Where(t => t.IsActive)
                .Select(t => t.Id)
                .ToListAsync();
        }

        // Get teams where user is a member
        var memberTeamIds = await _context.UserTeamMemberships
            .Where(m => m.UserId == userId && m.IsActive)
            .Select(m => m.TeamId)
            .ToListAsync();

        // Get teams where user is a lead (in case they're lead but not listed as member)
        var leadTeamIds = await _context.Teams
            .Where(t => t.TeamLeadId == userId && t.IsActive)
            .Select(t => t.Id)
            .ToListAsync();

        return memberTeamIds.Union(leadTeamIds).Distinct().ToList();
    }

    public async Task<string?> GetTeamRoleAsync(string userId, int teamId)
    {
        if (string.IsNullOrEmpty(userId))
            return null;

        // Check if team lead first
        var team = await _context.Teams.FindAsync(teamId);
        if (team != null && team.TeamLeadId == userId)
            return "Lead";

        // Check membership role
        var membership = await _context.UserTeamMemberships
            .FirstOrDefaultAsync(m => m.UserId == userId && m.TeamId == teamId && m.IsActive);

        return membership?.Role ?? (membership != null ? "Member" : null);
    }
}
