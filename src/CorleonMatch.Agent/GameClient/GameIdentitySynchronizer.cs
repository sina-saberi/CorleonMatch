using CorleonMatch.Agent.Authentication;
using CorleonMatch.Agent.Diagnostics;
using CorleonMatch.Agent.Realtime.Connections;
using CorleonMatch.Agent.ViewModels;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Agent.GameClient;

/// <summary>Synchronizes the local LAN identity while guarding account changes and explicit replacement consent.</summary>
internal sealed class GameIdentitySynchronizer(AgentRealtimeConnection realtime, SettingsViewModel settings,
    Func<AgentUser?> currentUser, Func<bool> disposed, Func<bool> signingOut, Func<bool> hasActive, AgentLog log)
{
    private string? _identityDecision;
    private bool _identitySyncBusy;

    /// <summary>Clears the previous account's identity decision when its session ends.</summary>
    internal void ResetDecision() => _identityDecision = null;

    /// <summary>Links a detected identity only while the same eligible session remains active.</summary>
    internal async Task SynchronizeAsync(bool allowReplacement, CancellationToken token)
    {
        if (disposed() || signingOut() || _identitySyncBusy || currentUser() is not { } user || settings.IsSearching || settings.IsSaving ||
            settings.GameIdentity is not { } identity || hasActive() || GameIdentityReader.HasLocalDedicatedServer()) return;
        _identitySyncBusy = true;
        try
        {
            var linked = await realtime.GetIdentityAsync(token);
            if (disposed() || signingOut() || currentUser()?.Id != user.Id || hasActive() || GameIdentityReader.HasLocalDedicatedServer() ||
                settings.GameIdentity?.SteamId64 != identity.SteamId64) return;
            if (linked.GameId == identity.SteamId64) return;
            // Background observations never propose replacing an established link.
            // A shared log is not evidence that the operator changed accounts.
            if (linked.GameId is not null && !allowReplacement) return;
            var decision = $"{user.Id}|{linked.GameId}|{identity.SteamId64}";
            if (!allowReplacement && _identityDecision == decision) return;
            if (linked.GameId is not null)
            {
                // Never silently replace another installation's association.
                _identityDecision = decision;
                if (!System.Windows.Application.Current.MainWindow.IsVisible) { _identityDecision = null; return; }
                if (System.Windows.MessageBox.Show(System.Windows.Application.Current.MainWindow,
                    $"Your linked LAN game ID is {linked.GameId}. This installation reports {identity.SteamId64}. Replace the linked ID?",
                    "Link game identity", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question,
                    System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
            }
            if (disposed() || signingOut() || currentUser()?.Id != user.Id || hasActive() || GameIdentityReader.HasLocalDedicatedServer() ||
                settings.GameIdentity?.SteamId64 != identity.SteamId64) return;
            _identityDecision = decision;
            await realtime.LinkIdentityAsync(new LinkGameIdentityCommand(identity.SteamId64, linked.GameId), token);
            log.Success("LAN game identity linked.");
        }
        catch (System.Net.Http.HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            log.Warning(ex.Message);
        }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException)
        {
            if (!disposed()) log.Warning("LAN game identity synchronization unavailable.");
        }
        finally { _identitySyncBusy = false; }
    }
}
