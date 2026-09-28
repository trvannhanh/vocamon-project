using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WordSoul.Api.Extensions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Hubs;

[Authorize(Roles = "Admin,SuperAdmin")]
public sealed class AiContentCollaborationHub(IAiContentCollaborationService collaboration) : Hub
{
    public static string GroupName(Guid recordId) => $"ai-content:{recordId:N}";

    public async Task WatchRecord(Guid recordId)
    {
        var actorUserId = Context.User?.GetUserId() ?? 0;
        if (actorUserId == 0) throw new HubException("AUTHENTICATION_REQUIRED");
        var snapshot = await collaboration.GetAsync(recordId, actorUserId, null, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(recordId));
        await Clients.Caller.SendAsync("AiContentPresenceChanged", snapshot, Context.ConnectionAborted);
    }

    public Task UnwatchRecord(Guid recordId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(recordId));
}
