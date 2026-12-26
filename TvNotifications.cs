using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Announcements;

/// <summary>Register after Jellyfin has built its plugin service collection.</summary>
public sealed class ServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection services, IServerApplicationHost applicationHost)
        => services.AddHostedService<TvNotifications>();
}

/// <summary>Send short messages to connected native TV clients without duplicating Web banners.</summary>
internal sealed class TvNotifications(ISessionManager sessions, IUserManager users, ILibraryManager libraries,
    ILogger<TvNotifications> logger) : BackgroundService
{
    private readonly Dictionary<(string Session, Guid User, string Item), string> _sent = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                if (Plugin.Instance is { Settings.EnableTvNotifications: true } plugin)
                    await DeliverAsync(plugin.Store.GetActive(), stoppingToken);
                else
                    _sent.Clear();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogWarning(ex, "Unable to check TV announcements"); }
        }
    }

    private static bool IsTv(SessionInfo session) =>
        (string.Equals(session.Client, "Jellyfin Android TV", StringComparison.OrdinalIgnoreCase)
         || string.Equals(session.Client, "Jellyfin for Android TV", StringComparison.OrdinalIgnoreCase)
         || string.Equals(session.Client, "Wholphin", StringComparison.OrdinalIgnoreCase))
        && session.UserId != Guid.Empty && session.SupportsRemoteControl
        && session.SupportedCommands.Contains(GeneralCommandType.DisplayMessage);

    private async Task DeliverAsync(IReadOnlyList<Announcement> active, CancellationToken token)
    {
        var items = active.Where(a =>
            (a.IncludeDeviceTypes.Count == 0 || a.IncludeDeviceTypes.Contains("tv", StringComparer.OrdinalIgnoreCase))
            && !a.ExcludeDeviceTypes.Contains("tv", StringComparer.OrdinalIgnoreCase)).ToArray();
        if (items.Length == 0)
        {
            _sent.Clear();
            return;
        }

        var connected = sessions.Sessions.Where(IsTv).ToArray();
        var viewers = connected.Select(s => (s.Id, s.UserId)).ToHashSet();
        var revisions = items.ToDictionary(a => a.Id, a => AnnouncementVisibility.Revision(a, null));
        foreach (var key in _sent.Keys.ToArray())
            if (!viewers.Contains((key.Session, key.User)) || !revisions.ContainsKey(key.Item))
                _sent.Remove(key);

        foreach (var session in connected)
        {
            try
            {
                var viewer = session.UserId;
                if (items.All(a => _sent.TryGetValue((session.Id, viewer, a.Id), out var sent) && sent == revisions[a.Id]))
                    continue;
                var user = users.GetUserById(viewer);
                if (user is null || user.HasPermission(PermissionKind.IsDisabled)) continue;
                HashSet<Guid>? allowed = null;
                foreach (var item in items)
                {
                    var key = (session.Id, viewer, item.Id);
                    var revision = revisions[item.Id];
                    if (_sent.TryGetValue(key, out var previous) && previous == revision) continue;
                    if (item.IncludeLibraryIds.Count > 0 || item.ExcludeLibraryIds.Count > 0)
                        allowed ??= libraries.GetUserRootFolder().GetChildren(user, true).Select(folder => folder.Id).ToHashSet();
                    if (!AnnouncementVisibility.CanRead(item, viewer, user.HasPermission(PermissionKind.IsAdministrator), allowed))
                        continue;
                    if (session.UserId != viewer || !IsTv(session)) break;
                    await sessions.SendMessageCommand(string.Empty, session.Id,
                        new MessageCommand { Header = item.Title, Text = item.Message, TimeoutMs = 8000 }, token);
                    _sent[key] = revision;
                    // Space multiple messages so they don't replace one another immediately.
                    break;
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Unable to deliver announcement to TV session {Session}", session.Id);
            }
        }
    }
}
