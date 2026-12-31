import { demoPlayerEnglish } from './demo-player'
import { pulseEnglish } from './pulse'
import { statisticsEnglish } from './statistics'
import { bodyHeatmapEnglish } from './body-heatmap'
import { tacticalMapEnglish } from './tactical-map'

export const en = {
  pulse: pulseEnglish,
  demoPlayer: { ...demoPlayerEnglish, sidebar: 'Spectator sidebar', matchInfo: 'Match information', unknownTournament: 'Tournament details unavailable', unknownMap: 'Map unavailable', players: 'Players', events: 'Event log', terrorists: 'Terrorists', counterTerrorists: 'Counter-Terrorists', noPlayerData: 'Player statistics are not available.', spectatedPlayer: 'Spectated player', kills: 'Kills', deaths: 'Deaths', headshots: 'Headshots', selectPlayer: 'Select a player to inspect.', spectatorFocusPending: 'Camera focus will be connected to demo playback.', liveVitalsUnavailable: 'Health, armor and equipment require demo state.', damageShort: 'DMG', round: 'Round', tick: 'Tick', noEventData: 'No event data available.', bombDataPending: 'Bomb plant events will appear when demo events are connected.', controls: 'Playback controls', seek: 'Seek', previous: 'Previous round', next: 'Next round', play: 'Play', speed: 'Playback speed', volume: 'Volume', fullscreen: 'Fullscreen', controlsUnavailable: 'Playback controls are unavailable until a demo is loaded.', title: 'Demo player', viewport: 'Spectator view', empty: 'No demo selected.' },
  states: { pageError: 'This page could not be displayed.', help: 'More information', empty: 'No results yet.' },
  casualMatches: {
    abort: 'Abort match',
    archive: 'Archive match',
    abortConfirm: 'Abort {{name}}? The hosting Agent will shut down its server when connected. Existing statistics and recordings will be preserved.',
    archiveConfirm: 'Archive {{name}}? It will disappear from lists, replays and statistics. Only an administrator can restore it.',
    abortSucceeded: 'Match aborted. The hosting Agent will shut down its server when connected.',
    archiveSucceeded: 'Match archived.',
    configurationHelp: 'Review the map and rules. Configuration can be edited before the match starts.',
    configurationInvalid: 'Check the settings and ensure the existing players fit within each team’s capacity.',
    changed: 'This match changed or has already started. Review its current configuration before trying again.',
    search: 'Search matches or maps',
    removeConfirm: 'Remove this player from the match?',
    resetConfirm: 'Discard the current match attempt and restart without warmup?',
    sections: 'Match sections',
    "title": "Matches",
    "casual": "Casual match",
    "deathmatch": "Deathmatch",
    "cancel": "Cancel",
    "create": "Create match",
    "name": "Match name",
    "mode": "Mode",
    "map": "Map",
    "empty": "No matches yet.",
    "choosePlayers": "Select at least one player or bot for each team.",
    "team": "Team",
    "noTeam": "Unassigned",
    "alpha": "Alpha",
    "bravo": "Bravo",
    "roster": "Roster",
    "report": "Match report",
    "player": "Player",
    "kills": "Kills",
    "deaths": "Deaths",
    "noReport": "Final player stats appear after the match ends.",
    "waiting": "Waiting for the selected players to join.",
    "start": "Start match",
    "finish": "Finish deathmatch",
    "stop": "Stop match",
    "pause": "Pause",
    "resume": "Resume",
    "recover": "Recover server",
    "offline": "Connect the hosting Agent to manage this match.",
    "setup": "Choose a mode, a map and the rules. Add players after saving.",
    "mapHint": "Choose one map for this match.",
    "setupRoster": "Assign players and bots on the match page before starting.",
    "weaponHint": "Select a weapon to ban it or allow it again. Choose a category to allow only its weapons, then adjust individual picks.",
    "banAll": "Ban all",
    "allowAll": "All allowed",
    "summary": "Match summary",
    "stage": "Awaiting teams",
    "randomSpawns": "Random spawns across the map",
    "freeForAll": "Free-for-all (everyone against everyone)",
    "deathmatchMinutes": "Deathmatch duration (minutes)",
    "duration": "{{duration}} min",
    "durationHint": "Free-for-all with random spawns. Play for 1–60 minutes. The clock stops during pauses.",
    "onlyCategory": "Only {{category}}",
    "saveRoster": "Save teams",
    "rosterError": "Could not save teams. Refresh the match and check the roster.",
    "teamLimit": "Up to {{countText}} players per team.",
    "createError": "Could not create the match. Check the match settings.",
    "operationError": "The Agent could not complete the operation.",
    "setupDeathmatch": "The host Agent prepares Deathmatch automatically.",
    "connect": "Game console command",
    "upcoming": "Ready to host",
    "ongoing": "In progress",
    "completed": "Completed",
    "aborted": "Stopped",
    "cancelled": "Cancelled",
    "unknown": "Unavailable",
    "confirmStop": "Stop this match without a final report?"
  },
  tacticalMap: tacticalMapEnglish,
  bodyHeatmap: bodyHeatmapEnglish,
  agentRelease: {
    currentLabel: 'Current release', newRelease: 'New release', dropFile: 'Drag and drop your executable', browse: 'Browse files', removeFile: 'Remove file',
    agent: 'CorleonMatch Agent', download: 'Download Agent', description: 'The Windows companion for Counter-Strike: Source tournaments.',
    join: 'Launch and join games with your linked player account.', host: 'Host tournaments and automatically capture match results.',
    portable: 'Portable Windows x64 executable. Windows requests administrator permission each time you launch it.', releaseInfo: 'Version {{version}} · {{size}} MB',
    updates: 'Receive new releases and approve updates in the Agent.', serverHint: 'If asked for the server address, enter {{server}}.',
    noRelease: 'No Agent release is available yet.', unavailable: 'Agent release information is unavailable.',
    manage: 'Agent releases', adminDescription: 'Publish a new portable Windows executable. All players will receive access to the latest version.',
    current: 'Current release: {{version}}', version: 'Release version', file: 'Portable Agent executable', publish: 'Publish release',
    versionFormat: 'Enter three numbers separated by dots, such as 1.2.0.', fileFormat: 'Select an EXE file up to 512 MB.',
    uploading: 'Uploading release…', published: 'Release published.', versionConflict: 'Choose a version newer than the current release.',
    preparing: 'Checking the executable…', resume: 'Resume upload', interrupted: 'Upload interrupted. Retry to resume.',
    resumeHint: 'After a refresh, enter the same version and select the same EXE to resume. Partial uploads are kept for 7 days.',
    uploadFailed: 'Release upload failed. Verify the executable, version and connection.',
  },
  gameLinkCode: { manualCopy: 'The command is selected. Use your browser’s Copy action.', title: 'Link game account', description: 'Paste this command in game chat during warmup, or during a casual match. It replaces your current game link, works once, and expires after 20 minutes. Keep it private.', command: 'Game chat command', expires: 'Expires at {{time}}', expired: 'This code has expired. Generate a new one.', copy: 'Copy command', copied: 'Copied', regenerate: 'Generate new code', failed: 'Could not generate a code. Check your connection and participation permissions.' },
  chartScroll: { region: 'Scrollable chart', hint: 'Swipe sideways to see the full chart.' },
  participantPicker: { title: 'Select players — {{team}}', hint: 'Check to add a player, uncheck to remove. Players assigned to the other team are unavailable.', noPlayers: 'No players found.' },

  gameAdmission: { connectCommand: 'Game console connection command', connectHint: 'Run this command in Counter-Strike: Source. During warmup, unlinked players can sign in from the in-game account panel.' },

  participantWithdrawal: { confirm: 'Remove this player from the tournament permanently?', remove: 'Remove player', error: 'Removal failed. Check the match is in warmup and the team retains a player.' },

  tournamentReportState: { unplayed: 'Tournament not played yet.', inProgress: 'Match in progress.', interrupted: 'Match interrupted.', processing: 'Analyzing.', missing: 'Match evidence missing.', failed: 'Analysis failed.', disabled: 'Analysis is disabled.' },

  statisticsPage: statisticsEnglish,

  reportEvidence: { personalWinRate: 'Your map win rate' },

  reprocessTournament: {"title":"Reprocess tournament","confirm":"Reprocess all recorded maps? Original captures and analysis history will be preserved.","queued":"Tournament reprocessing queued.","error":"Request failed. Check analysis status and try again."},
  reprocessMatch: { title: 'Reprocess match', confirm: 'Reprocess this recorded match? Original captures and analysis history will be preserved.' },

  "matchResults": {

    "join": "Launch & Join",

    "warmup": "Start warmup",

    "warmupRequired": "Enable tournament warmup before starting.",

    "start": "Start match",

    "pause": "Pause match",

    "resume": "Resume match",

    "recover": "Recover server",
    "resetMap": "Reset map",
    "resetConfirm": "Discard the current map attempt and start fresh warmup?",

    "sending": "Waiting for the Agent…",

    "agentReady": "Agent connected. Start will host the tournament on this operator’s machine.",

    "draw": "Draw",

    "operationAttention": "{{code}}",

    "AgentOffline": "Sign in to the Agent with this account on the host PC.",

    "MultipleAgents": "More than one Agent is signed in to this account. Keep only the intended host connected.",

    "AgentBusy": "The Agent is busy. Refresh the run state before another command.",

    "AgentNotReady": "Validate game installation and storage in the Agent.",

    "TournamentChanged": "The tournament changed. Refresh before operating.",

    "NotOwned": "The connected Agent does not own this run.",

    "operationFailedTitle": "Tournament operation failed",
    "AgentOperationFailed": "The Agent could not complete the operation.",
    "AnotherTournamentActive": "Another tournament is active. Complete or stop it first.",
    "RosterNotReady": "Assign a ready player to each team. All active participants must be ready and assigned.",
    "NoActiveRun": "No tournament run is active.",
    "OperationUnavailableInPhase": "This action is unavailable in the current phase.",
    "TournamentUnavailable": "This tournament or its run is unavailable.",
    "OperationForbidden": "You do not have permission to run this operation.",
    "OperationConnectionFailed": "The operation could not reach the server. Check the connection.",
    "OperationStorageFailed": "The Agent could not read or write a required file. Check host storage.",

    "OperationUnconfirmed": "The operation was not confirmed. Inspect the Agent and refresh before issuing another command.",

    "NotCaptured": "Awaiting match",

    "AwaitingUpload": "Awaiting evidence upload",

    "Pending": "Analysis pending",

    "Processing": "Analyzing",

    "Succeeded": "Analyzed",

    "Failed": "Analysis failed",

    "analysisDisabled": "Demo analysis is disabled or not configured. Server scores remain available.",

    "retry": "Retry failed analysis",

    "retryError": "Analysis retry was not confirmed. Refresh before trying again.",

    "coverage": "Coverage and provenance",

    "rounds": "Round outcomes",

    "score": "{{alpha}} : {{bravo}}",

    "waiting": "Match results are being synchronized."

}, operations: { phaseStarting: "Starting", phasePrepared: "Prepared", phaseWarmup: "Warmup", phaseLive: "Live", phasePaused: "Paused", phaseResetting: "Resetting map", phaseMapComplete: "MapComplete", phaseInterrupted: "Interrupted", phaseStopped: "Stopped", phaseCompleted: "Completed", addParticipant: "Add participant", removeParticipant: "Remove {{name}}", host: "Tournament host", roster: "Participant teams", bot: "BOT", alpha: "Alpha", bravo: "Bravo", empty: "No eligible tournaments", maps: "Maps", upcoming: "Upcoming", ongoing: "Ongoing", noMatch: "No server-confirmed match information is available.", adminOnly: "Player management requires administrator access." },

  monitoring: {
    system: 'System usage', ram: 'System RAM', containerRam: 'Container RAM', webRam: 'Web process RAM',
    disk: 'Backup disk', diskFree: '{{free}} free of {{total}}', uptime: 'Web uptime', hours: '{{value}} h', days: '{{value}} d',
    unavailable: 'Unavailable', bytes: '{{value}} B', kib: '{{value}} KiB', mib: '{{value}} MiB', gib: '{{value}} GiB',
    backups: 'Backups', backupNow: 'Back up now', schedule: 'Automatic backup every 24 hours. Keeps the latest two ZIPs.',
    scheduleOff: 'Automatic backups are disabled. Keeps the latest two ZIPs.', nextBackup: 'Next automatic backup: {{date}}',
    backupRunning: 'Preparing backup…', backupFailed: 'The backup failed. You can try again.', noBackups: 'No completed backups.',
    download: 'Download ZIP', deleteBackup: 'Delete backup from {{date}}',
    storage: 'Data storage', files: 'Storage files', database: 'Database',
    demos: 'Demo recordings', evidence: 'Match evidence', uploaded: 'Uploaded replay assets',
    other: 'Other stored objects', storageUnavailable: 'Some storage figures are unavailable.',
    noFiles: 'No files in this category.', previous: 'Previous', next: 'Next', delete: 'Delete', confirmDelete: 'Confirm deletion',
    deleteBackupHelp: 'This permanently deletes the selected ZIP from the server.',
    deleteAssetHelp: 'This permanently deletes the asset. Playback that requires it may become unavailable.',
    deleteReplayHelp: 'This permanently deletes the stored file. Affected recordings or match reprocessing may become unavailable.',
    deleteFile: 'Delete {{file}}', deleteFailed: 'Could not delete the file. Try again.',
    deleteBusy: 'The file changed, is in use, or a backup is running. Refresh and try again.',
  },
  replayAssets: {
    choose: 'Upload GLB', upload: 'Upload', replace: 'Replace asset', resume: 'Resume upload',
    format: 'Choose a .glb file up to {{limit}}. Use letters, numbers, underscores, or hyphens in the filename.',
    preparing: 'Checking file…', progress: 'Upload progress', uploaded: 'Asset uploaded.',
    interrupted: 'Upload paused. Resume when your connection is back.',
    invalid: 'This file could not be validated. Choose a valid GLB export.',
  },
  sessionArchive: {
    title: 'Archive', tournament: 'Tournament', restore: 'Restore', empty: 'No archived tournaments or matches.',
    confirm: 'Restore {{name}}? Its results will count toward reports and player statistics again.',
    failed: 'Could not restore this item. Refresh and try again.',
  },
  "adminSettings": {
    "archive": "Archive",

    "title": "Administration settings",

    "description": "Manage access, integrations and administrative activity.",

    "roles": "Roles & permissions",
    "general": "General",
    "monitoring": "Monitoring",

    "telegram": "Telegram integration",

    "logs": "Audit logs",

    "roleList": "Roles",

    "createRole": "Create role",

    "roleName": "Role name",

    "systemRole": "System role",

    "customRole": "Custom role",

    "assignedUsers": "Assigned users",

    "permissions": "Permissions",

    "permissionCatalog": "Permission catalog",

    "catalogHint": "Permission definitions are managed by the application.",

    "protectedRole": "The system role cannot be modified or deleted.",

    "deleteRole": "Delete role",

    "deleteConfirm": "Delete role {{name}}?",

    "duplicateRole": "Enter a unique role name.",

    "save": "Save changes",

    "saved": "Changes saved",

    "cancel": "Cancel",

    "tournaments": "Tournaments",

    "players": "Players",

    "reports": "Reports",

    "administration": "Administration",

    "view": "View",

    "create": "Create",

    "edit": "Edit",

    "start": "Start",

    "abort": "Abort",

    "remove": "Delete",

    "manage": "Manage",

    "viewTournaments": "View tournaments",
    "participateTournaments": "Participate in tournaments",
    "manageOwnTournaments": "Operate own tournaments",
    "manageAllTournaments": "Manage all tournaments",
    "manageUsers": "Manage player accounts",
    "manageAgents": "Manage agents",
    "administratorOnly": "Administrator only",
    "assignedRole": "Reassign all members before deleting this role.",

    "createTournaments": "Create tournaments",

    "editTournaments": "Edit tournaments",

    "startTournaments": "Start tournaments",

    "abortTournaments": "Abort tournaments",

    "viewPlayers": "View players",

    "createPlayers": "Create players",

    "editPlayers": "Edit players",

    "deletePlayers": "Delete players",

    "viewReports": "View reports",

    "manageRoles": "Manage roles",

    "managePulse": "Manage Pulse",
    "manageTelegram": "Manage Telegram",

    "viewLogs": "View audit logs",

    "bot": "Bot connection",

    "token": "Bot token",

    "tokenHint": "You can save and test the bot token with integration disabled. Add a Chat ID before enabling it.",

    "notConnected": "Not connected",
    "telegramEnabled": "Enable Telegram integration",
    "clearToken": "Remove saved bot token",
    "tokenConfigured": "Token saved securely.",
    "connected": "Connected",
    "telegramTestFailed": "Telegram request failed. Check the saved token, destination or proxy.",
    "telegramTokenRequired": "The Telegram bot token is not configured.",
    "telegramChatRequired": "The Telegram group is not configured.",
    "telegramProxyRequired": "Enter a proxy URL or turn off the proxy before saving.",
    "telegramSettingsInvalid": "Check the bot token format, Chat ID, Topic ID, and proxy URL before saving.",
    "telegramSaveFailed": "Could not save Telegram settings. Try again.",
    "messageSent": "Test message sent.",

    "testConnection": "Test connection",

    "testMessage": "Send test message",

    "group": "Bot & Group configuration",

    "chatId": "Chat ID",

    "topicId": "Topic ID (optional)",

    "proxy": "Proxy configuration",

    "proxyEnabled": "Use proxy",

    "proxyUrl": "Proxy address",

    "announcements": "Notifications",

    "announce": "Tournament announcements",

    "polls": "Ready and withdraw buttons",

    "results": "Match results",

    "highlights": "Highlights",

    "templates": "Message templates",

    "announcementTemplate": "Announcement template",

    "resultsTemplate": "Results template",

    "pollTemplate": "Poll question",

    "templateVariables": "Available variables: {{variables}}",

    "backendRequired": "Requires backend connection",

    "searchLogs": "Search audit logs",

    "allActions": "All actions",

    "allResources": "All resources",

    "actor": "Administrator",

    "action": "Action",

    "resource": "Resource",

    "timestamp": "Timestamp",

    "details": "Details",

    "before": "Before",

    "after": "After",

    "created": "Created",

    "updated": "Updated",

    "deleted": "Deleted",

    "configured": "Configured",
    "enabled": "Enabled",
    "disabled": "Disabled",
    "started": "Started",
    "completed": "Completed",
    "cancelled": "Cancelled",
    "aborted": "Aborted",
    "archived": "Archived",
    "restored": "Restored",

    "noLogs": "No matching audit entries",

    "roleResource": "Role",

    "telegramResource": "Telegram",

    "playerResource": "Player",

    "tournamentResource": "Tournament",
    "pulseResource": "Pulse",

    "all": "All",

    "previous": "Previous",

    "next": "Next",

    "count": "{{countText}} entries",

    "permissionCount": "{{countText}} permissions",

    "memberCount": "{{countText}} users",

    "noRole": "Select a role",

    "roleDescription": "Role description",

    "readOnly": "Read only",

    "showDetails": "View details",

    "roleCreated": "Role created",

    "roleUpdated": "Role updated",

    "roleDeleted": "Role deleted",

    "settingsUpdated": "Configuration updated",

    "botTokenPending": "Token storage and connection testing require the server.",

    "dateFrom": "From",

    "dateTo": "To",

    "clear": "Clear filters"

},

  "reports": {
    "availableHistory": "Metrics use maps with verified data. Maps missing a metric do not erase earlier results.",
    "metricMaps": "{{covered}} / {{total}} maps",
    filters: 'Filters',

    "totalSpending": "Total spending",

    "averagePurchase": "Average spend per player-round",

    "coveredPlayerRounds": "Player-rounds with spending data",

    "spendingCoverage": "Verified spending covers {{covered}} of {{total}} maps.",

    "spendingPlayerCoverage": "Coverage includes {{covered}} of {{total}} player-map records.",

    "spendingEvidenceUnavailable": "No verified purchase data for the selected filters.",

    "purchaseCategoryCoverage": "Item details cover {{covered}} of {{total}} player-rounds with spending data.",

    "purchaseCategoriesUnavailable": "No verified purchase item details.",

    "uncategorizedSpending": "Spending with unknown items",

    "purchaseBandDefinition": "Win rate by actual player-round spending: eco below $1,500, force $1,500–$3,999, full $4,000 or more. Carried equipment is excluded.",

    "purchaseCategory": { "primary": "Primary weapons", "secondary": "Secondary weapons", "armor": "Armor", "grenades": "Grenades", "equipment": "Equipment", "other": "Other purchases" },

    "weaponAccuracyCoverage": "Verified shots, hits and efficiency cover {{covered}} of {{total}} player-map records.",

    "costPerKill": "Cost per kill",

    "ecoWinRate": "Eco round win rate",

    "spendingDistribution": "Spending breakdown",

    "spendingByMatch": "Spending by match",

    "purchaseHabits": "Purchase habits",

    "economyLeaderboard": "Player economy",

    "equipment": "Equipment",

    "armor": "Armor",

    "grenades": "Grenades",

    "primaryWeapons": "Primary weapons",

    "secondaryWeapons": "Secondary weapons",

    "eco": "Eco",

    "force": "Force buy",

    "full": "Full buy",

    "buyType": "Buy type",

    "rounds": "Rounds",

    "spending": "Spending",

    "partnerships": "Partnerships",

    "bestDuo": "Best partnership",

    "mostPlayedDuo": "Most experienced duo",

    "averagePairWinRate": "Average pair win rate",

    "together": "Matches together",

    "pairWins": "Wins together",

    "pairWinRate": "Win rate together",

    "combinedKd": "Combined K/D",

    "chemistryMatrix": "Partnership win-rate matrix",

    "pairLeaderboard": "Partnership leaderboard",

    "pair": "Player pair",

    "minimumMatches": "Shared matches",

    "allPairs": "All pairs",

    "teamResults": "Historical team results",

    "teamComposition": "Team composition",

    "noPairs": "No partnerships match these filters",

    "selectPair": "Select a partnership",

    "pairHistory": "Partnership history",

    "opponent": "Opponent",

    "result": "Result",

    "victory": "Victory",

    "defeat": "Defeat",

    "noPairData": "No shared matches",

    "team": "Team",

    "low": "Low",

    "high": "High",

    "roundEconomy": "Performance by buy type",

    "purchaseCount": "Purchases",

    "roundsTogether": "Rounds together",

    "mapPerformance": "Map performance",

    "mapSpecialists": "Map specialists",

    "selectMap": "Select map",

    "mostPlayedMap": "Most played map",

    "mostCombat": "Most combat activity",

    "mapsPlayed": "Maps played",

    "sideBalance": "Side balance",

    "roundWinRate": "Round win rate",

    "roundsWon": "Rounds won",

    "roundsPlayed": "Rounds played",

    "mapActivity": "Matches by map",

    "heatmap": "Map heatmap",


    "deathLocations": "Death locations",

    "killLocations": "Kill locations",

    "heatmapUnavailable": "No verified position telemetry for the selected map.",

    "heatmapNoEvents": "No locations recorded for this mode.",

    "heatmapCoverage": "Recorded locations cover {{covered}} of {{total}} player-map records. Records without locations are excluded.",

    "mapShare": "Match share",

    "mapPlayers": "Players",

    "noMapResults": "No map activity for these filters",

    "sideKills": "Kills by side",

    "playerWinRate": "Match win rate",

    "weapon": "Weapon",

    "weaponCategory": "Weapon category",

    "allWeapons": "All weapons",

    "allCategories": "All categories",

    "weaponSearch": "Search weapons",

    "mostPopular": "Most kills",

    "mostAccurate": "Highest accuracy",

    "mostPlayersWithKills": "Most players with a kill",

    "mostWeaponUsers": "Most weapon users",

    "highestHeadshots": "Highest headshot rate",

    "weaponVariety": "Weapons used",

    "killDistribution": "Kills by weapon",

    "categoryDistribution": "Kills by category",

    "weaponPerformance": "Weapon performance",

    "weaponSpecialists": "Weapon specialists",

    "selectWeapon": "Select weapon",

    "shots": "Shots fired",

    "hits": "Hits",

    "accuracy": "Accuracy",

    "headshots": "Headshot rate",

    "killShare": "Kill share",

    "users": "Players using weapon",

    "killsPer100Shots": "Kills / 100 shots",

    "topPlayer": "Top player",

    "weaponKills": "Weapon kills",

    "headshotKills": "Headshot kills",

    "noWeaponResults": "No weapon activity for these filters",

    "selectPlayers": "Select players",

    "selectionHint": "Choose up to four players to compare.",

    "addPlayer": "Add player",

    "removePlayer": "Remove {{name}}",

    "compareMinimum": "Select at least two players to compare.",

    "skillComparison": "Skill comparison",

    "verifiedPerformance": "Verified performance",

    "noVerifiedShots": "No verified shots",

    "metricComparison": "Performance breakdown",

    "consistency": "Consistency",

    "killsPerMatch": "Kills per match",

    "deathsPerMatch": "Deaths per match",

    "metric": "Metric",

    "bestValue": "Best value",

    "combat": "Combat performance",

    "description": "Competitive performance across tournaments",

    "rankings": "Rankings",

    "comparison": "Player comparison",

    "weapons": "Weapon analytics",

    "maps": "Map analytics",

    "economy": "Economy",

    "chemistry": "Team chemistry",

    "period": "Period",

    "thisMonth": "This month",

    "lastMonth": "Last month",

    "allTime": "All time",

    "custom": "Custom range",

    "from": "From",

    "to": "To",

    "tournament": "Tournament",

    "allTournaments": "All tournaments",

    "map": "Map",

    "allMaps": "All maps",

    "side": "Side",

    "bothSides": "Both sides",

    "terrorist": "Terrorist",

    "counterTerrorist": "Counter-Terrorist",

    "reset": "Reset filters",

    "activePlayers": "Active players",

    "totalMatches": "Matches played",

    "totalKills": "Total kills",

    "averageRating": "Average rating",

    "averageKills": "Avg. kills / match",
    "leaderboard": "Player leaderboard",

    "rank": "Rank",

    "topThree": "Top performers",

    "ratingProgression": "Rating progression",

    "performance": "Performance by player",

    "noResults": "No results for the selected filters",

    "change": "Latest map rating change",

    "search": "Search players",

    "invalidRange": "Choose a valid date range",

    "wins": "Wins",

    "deaths": "Deaths",

    "kills": "Kills",

    "kd": "K/D",

    "winRate": "Win rate",

    "rating": "Rating",

    "player": "Player",

    "match": "Match",

    "matches": "Matches",

    "topRating": "Highest rating",

    "rankOne": "First place",

    "rankTwo": "Second place",

    "rankThree": "Third place"

},

  "common": {

    "close": "Close",

    "loading": "Loading…",

    "retry": "Retry",

    "connectionError": "Unable to connect to the server.",

    "notFound": "Page not found",

    "returnHome": "Return home",

    "more": "More",

    "comingSoon": "{{name}} – coming soon",

    "changeLanguage": "Switch to Persian"

  },

  "dashboard": { noReports: "No recorded matches", mapRecorded: "{{tournament}} · {{map}} recorded",

    "monthlyHighlights": "Monthly highlights",

    "mostKills": "Most kills",

    "bestClutch": "Best clutch",

    "clutchValue": "{{one}} vs {{four}}",

    "longestStreak": "Longest streak",

    "recentMatches": "Recent matches",

    "victory": "Victory",

    "defeat": "Defeat",

    "recentActivity": "Recent activity",

    "activityRegistered": "{{team}} registered for {{cup}}.",

    "activityResult": "Match result: {{alpha}} {{score}} {{nova}}.",

    "activityJoined": "{{name}} joined the community.",

    "activityRules": "Winter tournament rules updated.",

    "minutesAgo": "{{value}} min ago",

    "hoursAgo": "{{value}} hr ago",

    "skillComparison": "Player skill comparison",

    "aim": "Aim",

    "recoil": "Recoil",

    "awareness": "Awareness",

    "teamwork": "Teamwork",

    "survival": "Survival",

    "you": "You",

    "playerAverage": "Player average",

    "overallRating": "Overall rating",

    "monthlyRank": "Monthly rank",

    "favoriteWeapons": "Favorite weapons",

    "matchPerformance": "Match performance",

    "topPlayers": "Top players this month",

    "matchCount": "Matches",

    "last30Days": "Last 30 days",

    "summary": "Dashboard overview",

    "totalPlayers": "Total players",

    "activeTournaments": "Active tournaments",

    "winRate": "Overall win rate",

    "noUpcomingTournament": "No upcoming tournament",
    "noCompletedMaps": "No completed maps",
    "playerReadiness": "Player readiness",

    "dataUnavailable": "Awaiting data",

    "nextTournament": "Next tournament",

    "tournamentUnavailable": "Tournament not available",

    "scheduleUnavailable": "Schedule not available",

    "bannerDescription": "Tournament management and competition"

  },

  "tournaments": {

    "moreFilters": "More",

    "cancelled": "Cancelled",

    "aborted": "Aborted",

    "archived": "Archived",

    "description": "Explore upcoming competitions and previous tournament results.",

    "create": "Create tournament",

    "all": "All tournaments",

    "upcoming": "Upcoming",

    "ongoing": "In progress",

    "completed": "Completed",

    "filter": "Filter tournaments",

    "search": "Search tournaments or maps",

    "resultCount": "{{countText}} tournaments",

    "previewData": "Preview data",

    "empty": "No tournaments found",

    "clearFilters": "Clear filters",

    "winner": "Winner: {{name}}",

    "playerCount": "{{current}} / {{capacity}} players",

    "registration": "Player registration",

    "matchProgress": "Match progress",

    "viewResults": "View results",

    "viewDetails": "View details",

    "back": "Back to tournaments",

    "notFound": "Tournament not found",

    "overview": "Overview",

    "maps": "Maps and match order",

    "creationPending": "Tournament creation will be available when the tournament management service is implemented."

  },

  "form": {

    "pickDate": "Select date",

    "previousMonth": "Previous month",

    "nextMonth": "Next month"

  },

  "validation": {


    "warmupWeapons": "Select at least one warmup weapon that is allowed in the tournament.",

    "number": "Enter a whole number.",

    "range": "Value is outside the supported range.",

    "required": "This field is required.",

    "length": "Text exceeds the maximum length.",

    "date": "Select a valid date.",

    "time": "Enter a valid time (HH:mm).",

    "maps": "Select at least one valid map without duplicates.",

    "even": "Enter an even number.",

    "weapons": "Invalid weapon selection.",

    "future": "Schedule must be in the future.",

    "half": "Side switch must occur before the final round.",

    "buy": "Buy time cannot exceed round duration."

  },

  "weapons": {

    "pistols": "Pistols",

    "rifles": "Rifles",

    "snipers": "Sniper rifles",

    "smgs": "SMGs",

    "shotguns": "Shotguns",

    "machineGuns": "Machine guns"

  },

  "createTournament": {

    "subtitle": "Configure the competition and its match rules.",

    "general": "General information",

    "name": "Tournament name",

    "description": "Description (optional)",

    "date": "Scheduled date",

    "time": "Scheduled time",

    "generateEnglish": "Generate English name",

    "generatePersian": "Generate Persian name",

    "mapSelection": "Select maps",

    "mapHint": "Choose maps from the catalog. Custom maps will require agent installation before play.",

    "customMap": "Custom map — installation may be required",

    "matchOrder": "Match order",

    "moveUp": "Move up",

    "moveDown": "Move down",

    "matchSettings": "Match configuration",

    "rounds": "Rounds per map",

    "switchAfter": "Switch sides after (rounds)",

    "capacity": "Player capacity",

    "balanceRequired": "Teams are balanced automatically. Administrators can override the resulting teams before the tournament begins.",

    "serverSettings": "Game server settings",

    "roundTime": "Round duration (seconds)",

    "buyTime": "Buy time (seconds)",

    "freezeTime": "Freeze time (seconds)",

    "bombTime": "Bomb timer (seconds)",

    "startMoney": "Starting money ($)",

    "friendlyFire": "Friendly fire",

    "weaponRestrictions": "Weapon restrictions",

    "weaponHint": "Select weapons to prohibit during competitive play. G3SG1 is restricted by default.",

    "restrictedCount": "{{countText}} restricted",

    "allowAll": "Allow all",

    "restricted": "Restricted",

    "allowed": "Allowed",

    "summary": "Tournament summary",

    "totalRounds": "Total scheduled rounds",

    "cancel": "Cancel",

    "validated": "Configuration is valid. Saving tournaments will be available after the backend is implemented."

  },

  "tournamentStats": {

    "empty": "Statistics become available after the first completed match.",

    "preview": "Illustrative statistics — not actual demo results.",

    "mvp": "Tournament MVP",

    "mostKills": "Most kills",

    "accuracy": "Best accuracy",

    "clutch": "Best clutch",

    "streak": "Longest kill streak",

    "utility": "Best utility player",

    "leaderboard": "Player performance",

    "player": "Player",

    "kills": "Kills",

    "deaths": "Deaths",

    "kd": "K/D",

    "hs": "HS%",

    "adr": "ADR",

    "rating": "Rating",

    "comparison": "Team comparison",

    "rounds": "Rounds won",

    "tSide": "T-side rounds won",

    "ctSide": "CT-side rounds won",

    "pistolRounds": "Pistol rounds won",

    "clutches": "Clutches won",

    "utilityDamage": "Utility damage",

    "plants": "Bomb plants",

    "progression": "Performance by map",

    "weaponEfficiency": "Weapon efficiency"

  },

  "profile": {

    "overview": "Overview",

    "performance": "Performance",

    "weapons": "Weapons",

    "maps": "Maps",

    "history": "History",

    "settings": "Settings",

    "elite": "Elite",

    "veteran": "Veteran",

    "contender": "Contender",

    "unranked": "Unranked",

    "ownProfile": "Your profile",

    "attributes": "Player attributes",

    "achievements": "Career achievements",

    "progression": "Rating progression",

    "aim": "Aim",

    "firepower": "Firepower",

    "utility": "Utility",

    "support": "Support",

    "survival": "Survival",

    "clutch": "Clutch",

    "cups": "Tournaments won",

    "mvps": "Map MVPs",

    "bestKills": "Most kills in one map",

    "streak": "Longest kill streak",

    "clutchRate": "Clutch win rate",

    "killsPerRound": "Kills per round",

    "assistsPerRound": "Assists per round",

    "survivalRate": "Round survival rate",

    "mapRating": "Map rating",

    "historyDateNote": "Dates reflect the original evidence receipt.",

    "noWeaponKills": "No weapon kills recorded",

    "noMatches": "No matches found",

    "combat": "Combat",

    "kills": "Kills",

    "deaths": "Deaths",

    "assists": "Assists",

    "adr": "Damage per round",

    "accuracy": "Accuracy",

    "headshots": "Headshot percentage",

    "opening": "Opening duel success",

    "noOpeningDuels": "No opening duels",

    "openingEvidenceMissing": "Opening duel data is missing from these tournaments.",

    "accuracyEvidenceMissing": "Verified shot data is missing from these tournaments.",

    "noClutchAttempts": "No clutch attempts",

    "recordedMapCount": "{{value}} ({{covered}} of {{total}} maps)",

    "statUnavailable": "Unavailable",

    "utilityDamage": "Enemy HE damage",

    "flashes": "Flash throws",

    "plants": "Bomb plants",

    "defuses": "Bomb defuses",

    "teamplay": "Teamplay & economy",

    "trades": "Trade kills",

    "friendlyFire": "Friendly fire damage",

    "spendingPerRound": "Average spending per round",

    "comparison": "Performance comparison",

    "average": "Community average",

    "best": "Best performance",

    "weaponPerformance": "Weapon performance",

    "weapon": "Weapon",

    "win": "Win",

    "loss": "Loss",

    "tournament": "Tournament",

    "date": "Date",

    "map": "Map",

    "result": "Result",

    "kda": "K / D / A",

    "ratingChange": "Rating change",

    "personal": "Personal information",

    "editAvatar": "Edit profile picture",
    "avatarHint": "PNG, JPEG or static WebP, up to 2 MB and 4096 × 4096 pixels.",
    "avatarUnsaved": "Save your profile to keep this picture.",
    "avatarInvalid": "Choose a PNG, JPEG or WebP picture up to 2 MB.",
    "avatarReadFailed": "Could not read the picture. Select it again.",
    "avatar": "Profile picture",

    "removeAvatar": "Remove picture",

    "connected": "Connected accounts",

    "gameIdentity": "Counter-Strike: Source identity",

    "telegram": "Telegram identity",
    "linkTelegram": "Link Telegram",
    "unlinkTelegram": "Unlink Telegram",
    "openTelegram": "Open Telegram",
    "refreshTelegram": "Refresh account",
    "telegramLinkHint": "Start the bot in Telegram within 10 minutes, then refresh your account.",
    "telegramLinkFailed": "Could not link or unlink Telegram. Check that the integration is enabled.",

    "saved": "Changes saved",

    "security": "Security",

    "currentPassword": "Current password",

    "newPassword": "New password",

    "confirmPassword": "Confirm password",

    "changePassword": "Change password",

    "administration": "Administration",

    "enable": "Enable account",

    "disable": "Disable account",

    "disableConfirm": "Change account availability for {{name}}?",

    "connectedManaged": "Connected accounts are managed through verified account linking.",

    "passwordChangeUnavailable": "Password changes from this section are unavailable."

  },

  "players": {

    "create": "Create player",

    "search": "Search players...",

    "name": "Player",

    "matches": "Matches",

    "kd": "K/D",

    "winRate": "Win rate",

    "rating": "Rating",

    "actions": "Actions",

    "actionsFor": "Actions for {{name}}",

    "details": "View details",

    "edit": "Edit account",

    "reset": "Reset password",

    "delete": "Delete player",

    "adminRequired": "Administrator privileges required",

    "noSelfDelete": "You cannot delete your own account",

    "deleteConfirm": "Delete {{name}} and their login account? Players referenced by tournament history cannot be deleted.",

    "resetConfirm": "Generate a temporary password for {{name}}?",

    "temporaryPreview": "Temporary password for this demonstration only. No account credentials have changed.",

    "temporaryPassword": "Copy this new password. It will only be displayed here once.",

    "botAccountUnavailable": "Bots have no login account.",

    "deleteReferenced": "This player is referenced by tournament history and cannot be deleted. You can disable their account instead.",

    "operationFailed": "The account operation could not be completed.",

    "password": "Temporary password",

    "empty": "No players found",

    "count": "{{countText}} players",

    "previous": "Previous page",

    "next": "Next page",

    "back": "Back to players",

    "username": "Username",

    "email": "Email",

    "role": "Role",

    "regular": "Player",

    "administrator": "Administrator",

    "invalid": "Enter a name and a unique username.",

    "save": "Save changes"

  },

  "tournamentParticipation": {

    "ready": "Mark as ready",

    "notReady": "Cancel readiness",

    "full": "Tournament full",

    "failed": "Participation could not be updated. Please try again."

  },

  "tournamentTeams": { estimatedRatings: "Unrated players use an estimated rating for team balance.", estimatedRatingTotal: "Estimated combined rating",

    "swapPlayer": "Swap or drag {{name}}",

    "autoBalance": "Auto-balance",

    "addBots": "Manage bots",
    "addPlayers": "Add players",
    "addPlayersHint": "Select players to confirm their participation and assign them to teams.",
    "playerSlots": "{{selected}} selected · {{available}} open slots",
    "addPlayersError": "Could not add the selected players. Check the available slots and try again.",

    "botInstructions": "Select or deselect bots to manage the roster. Maximum bots: {{capacityText}}.",

    "botSelectionCount": "{{selected}} / {{capacityText}} bots selected",

    "botCapacityError": "Too many bots selected. Deselect bots or increase match capacity." ,

    "loadingBots": "Loading bots...",

    "noBots": "No available bots.",

    "botError": "Could not update bots. Check capacity or refresh the match.",

    "confirmBots": "Save bots",

    "instructions": "Drag a player onto another player to swap their positions, or select two players. Auto-balance uses recorded player ratings.",

    "readOnly": "Team assignments are read-only. Administrators can change teams before the tournament starts.",

    "ratingTotal": "Combined rating"

  },

  "tournamentActions": {

    "title": "Actions",

    "archive": "Archive tournament",

    "restore": "Restore tournament",

    "cancel": "Cancel tournament",

    "abort": "Abort tournament",

    "archiveConfirm": "Archive {{name}}? It will disappear from lists, replays and statistics. Only an administrator can restore it.",

    "restoreConfirm": "Restore {{name}} to the normal tournament list?",

    "cancelConfirm": "Cancel {{name}} before competitive play begins?",

    "abortConfirm": "Abort {{name}}? Completed matches and available results will be retained.",

    "preview": "This action changes preview data only. No game server or database is affected."

  },

  "tournamentDetails": {

    "configuration": "Configuration",

    "noRestrictions": "All competitive weapons are allowed.",

    "back": "Back to tournament",

    "editConfiguration": "Edit configuration",

    "viewConfiguration": "View configuration",

    "saveChanges": "Save changes",

    "locked": "This configuration is read-only. Competitive rules are locked after the tournament starts.",

    "previewSaved": "Changes saved for this preview session only. Database persistence is not implemented yet.",

    "previewNotice": "Preview data — participants and team assignments are illustrative.",

    "mapCount": "Maps",

    "roundCount": "Rounds",

    "registered": "Registered",

    "ready": "Ready",

    "notReady": "Not ready",

    "winningTeam": "Winning team",

    "sections": "Tournament sections",

    "overview": "Overview",

    "teams": "Teams",

    "matches": "Matches",

    "statistics": "Statistics",

    "participants": "Participants",

    "operations": "Operations center",

    "agentPending": "Game server controls will be available when the agent is connected.",

    "prepareServer": "Prepare server",

    "matchControls": "Match controls",

    "teamBalance": "Automatic team balance",

    "balancePreview": "Illustrative team split. Automatic balancing and manual overrides will be connected to the tournament service.",

    "team": "Team",

    "resultsPending": "Detailed match results and player statistics will be available after demo processing."

  },

  "warmup": {

    "deathmatch": "Free-for-all warmup with random spawns. Choose a loadout from the allowed weapons in the in-game menu.",

    "maps": "Tournament map order",

    "applyConfig": "Apply configuration",

    "title": "Warmup configuration",

    "description": "Configure the preparation period before competitive play.",

    "enabled": "Enable warmup",

    "unlimitedMoney": "Unlimited money",

    "instantRespawn": "Instant respawn",

    "friendlyFire": "Friendly fire during warmup",

    "allowedWeapons": "Allowed weapons",

    "weaponPickerHint": "Tournament bans also apply during warmup.",

    "pistolsOnly": "Pistols only",

    "allowedCount": "{{countText}} allowed",

    "selectFamily": "Select family",

    "deselectFamily": "Deselect family",

    "applyWeapons": "Apply selection",

    "manualStart": "The official match always starts only after administrator confirmation. Warmup statistics are excluded from competitive results.",

    "on": "Enabled",

    "off": "Disabled"

  },

  "navigation": {

    "dashboard": "Dashboard",

    "tournaments": "Tournaments",

    "players": "Players",

    "profile": "Profile",

    "reports": "Reports",

    "settings": "Settings",

    "main": "Main navigation",

    "mobile": "Mobile navigation"

  },

  "header": {

    "notifications": "Notifications (coming soon)",

    "messages": "Messages (coming soon)",

    "signOut": "Sign out",

    "signingOut": "Signing out…",

    "signOutError": "Unable to sign out. Please try again."

  },

  "auth": {

    "signIn": "Sign in",

    "description": "Sign in to CorleonMatch.",

    "username": "Username",

    "password": "Password",

    "signingIn": "Signing in…",

    "invalidCredentials": "Invalid username or password.",

    "signInError": "Unable to sign in. Please try again.",
    "changePassword": "Change password",
    "changePasswordDescription": "Choose your own password before continuing.",
    "temporaryPassword": "Current temporary password",
    "newPassword": "New password",
    "confirmPassword": "Confirm new password",
    "passwordRequirements": "Use at least six characters, including a lowercase letter and a number.",
    "passwordMismatch": "The new passwords do not match.",
    "passwordUnchanged": "Choose a password different from your temporary password.",
    "changePasswordError": "Check your current password and the new password requirements, then try again."

  }

} as const

