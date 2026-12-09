#include <sourcemod>
#pragma newdecls required

public Plugin myinfo = {name = "CorleonMatch roster", author = "CorleonMatch", description = "Read-only player side observation", version = "1.0"};

public void OnPluginStart()
{
    RegServerCmd("corleon_roster", ObserveRoster);
}

public Action ObserveRoster(int args)
{
    char auth[32];
    int count = 0;
    for (int client = 1; client <= MaxClients; client++)
    {
        if (!IsClientInGame(client) || IsFakeClient(client) || IsClientSourceTV(client))
            continue;
        if (!GetClientAuthId(client, AuthId_SteamID64, auth, sizeof(auth), true))
            continue;
        PrintToServer("CMR1 %s %d", auth, GetClientTeam(client));
        count++;
    }
    PrintToServer("CMR1 END %d", count);
    return Plugin_Handled;
}
