using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace Compliance_Tracker.Hubs
{
    [Authorize]
    public class MessageHub : Hub
    {
        /// <summary>
        /// Join a team's channel group for receiving real-time updates
        /// </summary>
        public async Task JoinChannel(string teamId, string channelId)
        {
            var groupName = GetChannelGroupName(teamId, channelId);
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            // Also join the team group for team-wide notifications
            var teamGroupName = GetTeamGroupName(teamId);
            await Groups.AddToGroupAsync(Context.ConnectionId, teamGroupName);
        }

        /// <summary>
        /// Leave a channel group
        /// </summary>
        public async Task LeaveChannel(string teamId, string channelId)
        {
            var groupName = GetChannelGroupName(teamId, channelId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }

        /// <summary>
        /// Broadcast when user starts typing
        /// </summary>
        public async Task UserTyping(string teamId, string channelId, string userName)
        {
            var groupName = GetChannelGroupName(teamId, channelId);
            await Clients.OthersInGroup(groupName).SendAsync("UserTyping", userName);
        }

        /// <summary>
        /// Broadcast when user stops typing
        /// </summary>
        public async Task UserStoppedTyping(string teamId, string channelId, string userName)
        {
            var groupName = GetChannelGroupName(teamId, channelId);
            await Clients.OthersInGroup(groupName).SendAsync("UserStoppedTyping", userName);
        }

        /// <summary>
        /// Helper method to generate consistent channel group names
        /// </summary>
        private static string GetChannelGroupName(string teamId, string channelId)
        {
            return $"team_{teamId}_channel_{channelId}";
        }

        /// <summary>
        /// Helper method to generate consistent team group names
        /// </summary>
        private static string GetTeamGroupName(string teamId)
        {
            return $"team_{teamId}";
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await base.OnDisconnectedAsync(exception);
        }
    }
}
