using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Domain.Tournaments.Policies;
using CorleonMatch.Domain.Tournaments.ValueObjects;

namespace CorleonMatch.Domain.Tournaments.Entities;

public sealed class Tournament
{
    private readonly List<TournamentParticipant> _participants = [];
    private readonly List<TournamentMap> _maps = [];
    private readonly List<TournamentTeam> _teams = [];
    private readonly List<TournamentTeamMember> _teamMembers = [];
    private readonly List<string> _restrictedWeapons = [];
    private readonly List<string> _warmupWeapons = [];

    private Tournament() { }

    public Guid Id { get; private set; }
    public Guid Version { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public string Description { get; private set; } = "";
    public string HostUserId { get; private set; } = null!;
    public DateOnly ScheduledDate { get; private set; }
    public TimeOnly ScheduledTime { get; private set; }
    public SessionKind Kind { get; private set; }
    public int? DeathmatchMinutes { get; private set; }
    public bool RandomSpawns { get; private set; } = true;
    public bool FreeForAll { get; private set; } = true;
    public int Capacity { get; private set; }
    public TournamentStatus Status { get; private set; }
    public bool IsArchived { get; private set; }
    public DateOnly CreatedDate { get; private set; }
    public TimeOnly CreatedTime { get; private set; }
    public DateOnly? UpdatedDate { get; private set; }
    public TimeOnly? UpdatedTime { get; private set; }
    public MatchConfiguration Configuration { get; private set; } = null!;
    public WarmupConfiguration Warmup { get; private set; } = null!;
    public IReadOnlyList<TournamentParticipant> Participants => _participants.AsReadOnly();
    public IReadOnlyList<TournamentMap> Maps => _maps.AsReadOnly();
    public IReadOnlyList<TournamentTeam> Teams => _teams.AsReadOnly();
    public IReadOnlyList<TournamentTeamMember> TeamMembers => _teamMembers.AsReadOnly();
    public IReadOnlyList<string> RestrictedWeapons => _restrictedWeapons.AsReadOnly();
    public IReadOnlyList<string> WarmupWeapons => _warmupWeapons.AsReadOnly();

    public static Tournament Create(string hostUserId, string name, string description,
        DateOnly scheduledDate, TimeOnly scheduledTime, IEnumerable<string> maps,
        MatchConfiguration? configuration = null, WarmupConfiguration? warmup = null,
        int capacity = 10, IEnumerable<string>? warmupMaps = null,
        IEnumerable<string>? warmupWeapons = null, IEnumerable<string>? restrictedWeapons = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostUserId);
        var now = DateTime.UtcNow;
        var tournament = new Tournament
        {
            Id = Guid.NewGuid(), HostUserId = hostUserId,
            Status = TournamentStatus.Upcoming,
            CreatedDate = DateOnly.FromDateTime(now), CreatedTime = TimeOnly.FromDateTime(now)
        };
        tournament.Configure(name, description, scheduledDate, scheduledTime, maps,
            configuration ?? new MatchConfiguration(), warmup ?? new WarmupConfiguration(),
            capacity, warmupMaps, warmupWeapons, restrictedWeapons, now);
        tournament._teams.Add(new TournamentTeam(tournament.Id, TeamSide.Alpha));
        tournament._teams.Add(new TournamentTeam(tournament.Id, TeamSide.Bravo));
        return tournament;
    }

    public static Tournament CreateCasual(string hostUserId, string name, string map, SessionKind kind,
        string description, MatchConfiguration configuration, int capacity, IReadOnlyList<string> restrictedWeapons,
        int deathmatchMinutes = 5, bool randomSpawns = true, bool freeForAll = true)
    {
        if (kind is not (SessionKind.Casual or SessionKind.Deathmatch))
            throw new ArgumentOutOfRangeException(nameof(kind));
        ArgumentNullException.ThrowIfNull(restrictedWeapons);
        var now = DateTime.UtcNow;
        var match = Create(hostUserId, name, description, DateOnly.FromDateTime(now), TimeOnly.FromDateTime(now),
            [map], configuration, new WarmupConfiguration(false), capacity, restrictedWeapons: restrictedWeapons);
        if (kind == SessionKind.Deathmatch)
        {
            if (deathmatchMinutes is < 1 or > 60) throw new ArgumentOutOfRangeException(nameof(deathmatchMinutes));
            match.DeathmatchMinutes = deathmatchMinutes;
            match.RandomSpawns = randomSpawns;
            match.FreeForAll = freeForAll;
        }
        match.Kind = kind;
        return match;
    }

    public void Edit(string actorId, bool isAdministrator, string name, string description,
        DateOnly scheduledDate, TimeOnly scheduledTime, IEnumerable<string> maps,
        MatchConfiguration configuration, WarmupConfiguration warmup, int capacity,
        IEnumerable<string> warmupMaps, IEnumerable<string> warmupWeapons, IEnumerable<string> restrictedWeapons)
    {
        DemandManagement(actorId, isAdministrator);
        DemandUpcoming();
        var now = DateTime.UtcNow;
        Configure(name, description, scheduledDate, scheduledTime, maps, configuration,
            warmup, capacity, warmupMaps, warmupWeapons, restrictedWeapons, now);
        Touch(now);
    }

    public void EditCasual(string actorId, bool isAdministrator, string name, string description,
        string map, MatchConfiguration configuration, int capacity, IReadOnlyList<string> restrictedWeapons,
        int deathmatchMinutes = 5, bool randomSpawns = true, bool freeForAll = true)
    {
        DemandManagement(actorId, isAdministrator);
        DemandUpcoming();
        if (Kind == SessionKind.Tournament) throw new InvalidOperationException("A standalone match is required.");
        ArgumentNullException.ThrowIfNull(restrictedWeapons);
        if (Kind == SessionKind.Deathmatch && deathmatchMinutes is < 1 or > 60)
            throw new ArgumentOutOfRangeException(nameof(deathmatchMinutes));
        // Configure normally clears oversized teams. An edit must preserve the roster instead.
        if (_teams.Any(t => _teamMembers.Count(m => m.TeamId == t.Id) > capacity / 2))
            throw new ArgumentException("Capacity must accommodate the existing teams.");
        var now = DateTime.UtcNow;
        Configure(name, description, ScheduledDate, ScheduledTime, [map], configuration,
            new WarmupConfiguration(false), capacity, [], [], restrictedWeapons, now);
        if (Kind == SessionKind.Deathmatch)
        {
            DeathmatchMinutes = deathmatchMinutes;
            RandomSpawns = randomSpawns;
            FreeForAll = freeForAll;
        }
        Touch(now);
    }

    private void Configure(string name, string description, DateOnly date, TimeOnly time,
        IEnumerable<string> maps, MatchConfiguration configuration, WarmupConfiguration warmup,
        int capacity, IEnumerable<string>? warmupMaps, IEnumerable<string>? warmupWeapons,
        IEnumerable<string>? restrictedWeapons, DateTime now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(warmup);
        if (name.Trim().Length > 100 || description.Length > 1000) throw new ArgumentException("Invalid name or description length.");
        if (capacity is < 2 or > 32 || capacity % 2 != 0 || ActiveParticipants().Count() > capacity)
            throw new ArgumentOutOfRangeException(nameof(capacity));
        var mapNames = ValidateMaps(maps);
        var warmupNames = warmup.Enabled ? ValidateMaps(warmupMaps ?? mapNames) : [];
        if (mapNames.Any(map => map.Equals("aim_warmup", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Warmup-only maps cannot be used for official matches.");
        if (warmupNames.Length > mapNames.Length)
            throw new ArgumentException("Select no more warmup maps than official maps.");
        var allowed = WeaponRestrictions.Validate(warmupWeapons ?? WeaponRestrictions.DefaultWarmupWeapons);
        var banned = WeaponRestrictions.Validate(restrictedWeapons ?? WeaponRestrictions.DefaultRestrictedWeapons);
        if (warmup.Enabled && allowed.Length == 0) throw new ArgumentException("Warmup requires allowed weapons.");
        Name = name.Trim(); Description = description; ScheduledDate = date; ScheduledTime = time;
        Capacity = capacity; Configuration = configuration; Warmup = warmup;
        _maps.RemoveAll(m => m.Order > mapNames.Length);
        for (var index = 0; index < mapNames.Length; index++)
        {
            var map = mapNames[index];
            var warmupMap = warmup.Enabled ? warmupNames[index % warmupNames.Length] : null;
            var warmupEnabled = warmup.Enabled && (index == 0 || warmup.BeforeEveryMap);
            var existing = _maps.SingleOrDefault(m => m.Order == index + 1);
            if (existing is null) _maps.Add(new TournamentMap(Id, map, index + 1, warmupEnabled, warmupMap));
            else existing.Configure(map, warmupEnabled, warmupMap);
        }
        _warmupWeapons.Clear(); _warmupWeapons.AddRange(allowed);
        _restrictedWeapons.Clear(); _restrictedWeapons.AddRange(banned);
        if (_teams.Any(t => _teamMembers.Count(m => m.TeamId == t.Id) > capacity / 2)) _teamMembers.Clear();
    }

    private static string[] ValidateMaps(IEnumerable<string> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        var names = maps.ToArray();
        if (names.Length == 0 || names.Any(n => string.IsNullOrWhiteSpace(n) || n.Length > 128 ||
            !n.All(c => char.IsAsciiLetterOrDigit(c) || c == '_' || c == '-')) ||
            names.Distinct(StringComparer.OrdinalIgnoreCase).Count() != names.Length)
            throw new ArgumentException("Map names must be safe, nonempty and unique.");
        return names;
    }

    public void AssignHost(string actorId, bool isAdministrator, string hostUserId)
    {
        DemandManagement(actorId, isAdministrator); DemandUpcoming();
        ArgumentException.ThrowIfNullOrWhiteSpace(hostUserId);
        HostUserId = hostUserId; Touch(DateTime.UtcNow);
    }

    public void Join(string userId)
    {
        DemandUpcoming();
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var participant = _participants.SingleOrDefault(p => p.UserId == userId);
        if (participant is not null && participant.Status != ParticipantStatus.Withdrawn) return;
        TournamentParticipationPolicy.DemandCapacity(ActiveParticipants().Count(), Capacity);
        if (participant is null) _participants.Add(new TournamentParticipant(Id, userId));
        else participant.SetStatus(ParticipantStatus.Registered);
        Touch(DateTime.UtcNow);
    }

    public void SetReady(string userId, bool ready)
    {
        DemandUpcoming();
        var participant = ActiveParticipants().SingleOrDefault(p => p.UserId == userId)
            ?? throw new InvalidOperationException("Player must join first.");
        var status = ready ? ParticipantStatus.Ready : ParticipantStatus.Registered;
        if (participant.Status == status) return;
        participant.SetStatus(status);
        if (!ready) _teamMembers.RemoveAll(m => m.ParticipantId == participant.Id);
        Touch(DateTime.UtcNow);
    }

    // Self-confirmation assigns only the calling participant to an available team.
    public void ConfirmParticipation(string userId)
    {
        SetReady(userId, true);
        var participant = ActiveParticipants().Single(p => p.UserId == userId);
        if (_teamMembers.Any(m => m.ParticipantId == participant.Id)) return;
        var team = _teams.OrderBy(t => _teamMembers.Count(m => m.TeamId == t.Id))
            .ThenBy(t => t.Side).First();
        if (_teamMembers.Count(m => m.TeamId == team.Id) >= Capacity / 2)
            throw new InvalidOperationException("No team slot available.");
        _teamMembers.Add(new TournamentTeamMember(Id, team.Id, participant.Id));
        Touch(DateTime.UtcNow);
    }

    public void Withdraw(string userId)
    {
        DemandUpcoming();
        WithdrawCore(userId);
    }

    public void WithdrawDuringWarmup(string actorId, bool isAdministrator, string userId)
    {
        DemandManagement(actorId, isAdministrator);
        if (IsArchived || Status != TournamentStatus.Ongoing) throw new InvalidOperationException("An active tournament is required.");
        var participant = ActiveParticipants().SingleOrDefault(p => p.UserId == userId);
        if (participant is null) return;
        var assignment = _teamMembers.SingleOrDefault(m => m.ParticipantId == participant.Id);
        if (assignment is not null && !_teamMembers.Any(m => m.TeamId == assignment.TeamId &&
            m.ParticipantId != participant.Id && ActiveParticipants().Any(p => p.Id == m.ParticipantId && p.Status == ParticipantStatus.Ready)))
            throw new InvalidOperationException("Each team must retain a participant.");
        WithdrawCore(userId);
    }

    private void WithdrawCore(string userId)
    {
        var participant = ActiveParticipants().SingleOrDefault(p => p.UserId == userId);
        if (participant is null) return;
        participant.SetStatus(ParticipantStatus.Withdrawn);
        _teamMembers.RemoveAll(m => m.ParticipantId == participant.Id);
        Touch(DateTime.UtcNow);
    }

    // Both automatic balancing and manual edits submit a complete proposed assignment.
    public void AssignTeams(string actorId, bool isAdministrator, IEnumerable<string> alpha, IEnumerable<string> bravo)
    {
        DemandManagement(actorId, isAdministrator);
        DemandUpcoming();
        var a = alpha.ToArray(); var b = bravo.ToArray();
        var ready = _participants.Where(p => p.Status == ParticipantStatus.Ready).ToDictionary(p => p.UserId);
        var all = a.Concat(b).ToArray();
        if (a.Length > Capacity / 2 || b.Length > Capacity / 2 ||
            all.Distinct(StringComparer.Ordinal).Count() != all.Length || all.Any(id => !ready.ContainsKey(id)))
            throw new InvalidOperationException("Assignments must contain unique ready players within team capacity.");
        var alphaId = _teams.Single(t => t.Side == TeamSide.Alpha).Id;
        var bravoId = _teams.Single(t => t.Side == TeamSide.Bravo).Id;
        var assignments = a.Select(id => (ParticipantId: ready[id].Id, TeamId: alphaId))
            .Concat(b.Select(id => (ParticipantId: ready[id].Id, TeamId: bravoId))).ToDictionary(x => x.ParticipantId, x => x.TeamId);
        _teamMembers.RemoveAll(m => !assignments.ContainsKey(m.ParticipantId));
        foreach (var (participantId, teamId) in assignments)
        {
            var member = _teamMembers.SingleOrDefault(m => m.ParticipantId == participantId);
            if (member is null) _teamMembers.Add(new TournamentTeamMember(Id, teamId, participantId));
            else member.Assign(teamId);
        }
        Touch(DateTime.UtcNow);
    }

    public void Start(string actorId, bool isAdministrator)
    {
        DemandManagement(actorId, isAdministrator);
        DemandUpcoming();
        TournamentStartPolicy.DemandReady(this);
        Status = TournamentStatus.Ongoing;
        Touch(DateTime.UtcNow);
    }

    public void Complete(string actorId, bool isAdministrator) => Transition(actorId, isAdministrator, TournamentStatus.Ongoing, TournamentStatus.Completed);
    public void Abort(string actorId, bool isAdministrator) => Transition(actorId, isAdministrator, TournamentStatus.Ongoing, TournamentStatus.Aborted);
    public void Cancel(string actorId, bool isAdministrator) => Transition(actorId, isAdministrator, TournamentStatus.Upcoming, TournamentStatus.Cancelled);

    public void Archive(string actorId, bool isAdministrator)
    {
        DemandManagement(actorId, isAdministrator);
        if (Status == TournamentStatus.Ongoing) throw new InvalidOperationException("An ongoing tournament cannot be archived.");
        if (IsArchived) return;
        IsArchived = true;
        Touch(DateTime.UtcNow);
    }

    public void Restore(string actorId, bool isAdministrator)
    {
        DemandManagement(actorId, isAdministrator);
        if (!IsArchived) return;
        IsArchived = false;
        Touch(DateTime.UtcNow);
    }

    private IEnumerable<TournamentParticipant> ActiveParticipants() => _participants.Where(p => p.Status != ParticipantStatus.Withdrawn);
    private void DemandManagement(string actorId, bool isAdministrator)
    {
        if (!TournamentAccess.CanManage(actorId, HostUserId, isAdministrator))
            throw new UnauthorizedAccessException("Only the tournament host or an administrator may manage it.");
    }
    private void DemandUpcoming()
    {
        if (IsArchived || Status != TournamentStatus.Upcoming) throw new InvalidOperationException("Tournament is not editable.");
    }
    private void Transition(string actorId, bool isAdministrator, TournamentStatus from, TournamentStatus to)
    {
        DemandManagement(actorId, isAdministrator);
        if (IsArchived || Status != from) throw new InvalidOperationException("Invalid tournament transition.");
        Status = to;
        Touch(DateTime.UtcNow);
    }
    private void Touch(DateTime now)
    {
        Version = Guid.NewGuid();
        UpdatedDate = DateOnly.FromDateTime(now);
        UpdatedTime = TimeOnly.FromDateTime(now);
    }
}
