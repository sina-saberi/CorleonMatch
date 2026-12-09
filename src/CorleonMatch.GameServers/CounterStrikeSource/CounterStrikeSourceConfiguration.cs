using System.Globalization;
using System.Security.Cryptography;

namespace CorleonMatch.GameServers.CounterStrikeSource;

public sealed class CounterStrikeSourceConfiguration
{
    private readonly Dictionary<string, string> _commands = new(StringComparer.Ordinal);
    private string? _map;
    private int _players = 10;
    private string _rcon = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    private string _password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    private CounterStrikeSourceConfiguration Set(string name, string value)
    {
        if (value.Any(c => char.IsControl(c) || c is '"' or ';' or '\\'))
            throw new ArgumentException("Invalid console value.", nameof(value));
        _commands[name] = value;
        return this;
    }

    private CounterStrikeSourceConfiguration Number(string name, double value)
    {
        if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        return Set(name, value.ToString("0.######", CultureInfo.InvariantCulture));
    }

    private CounterStrikeSourceConfiguration Toggle(string name, bool enabled) => Number(name, enabled ? 1 : 0);

    public CounterStrikeSourceConfiguration HostName(string value) => Set("hostname", value);
    public CounterStrikeSourceConfiguration SvLan(int value) => value is 0 or 1 ? Number("sv_lan", value) : throw new ArgumentOutOfRangeException(nameof(value));
    public CounterStrikeSourceConfiguration Password(string value) { Set("sv_password", value); _password = value; return this; }
    public CounterStrikeSourceConfiguration RconPassword(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("RCON requires a password.", nameof(value));
        Set("rcon_password", value); _rcon = value; return this;
    }
    public CounterStrikeSourceConfiguration MaxPlayers(int value)
    {
        if (value is < 2 or > 64) throw new ArgumentOutOfRangeException(nameof(value));
        _players = value; return this;
    }
    public CounterStrikeSourceConfiguration Map(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 128 || !value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-'))
            throw new ArgumentException("Invalid map name.", nameof(value));
        _map = value; return this;
    }
    public CounterStrikeSourceConfiguration MaxRounds(int value) => Number("mp_maxrounds", value);
    public CounterStrikeSourceConfiguration RoundTime(double minutes) => Number("mp_roundtime", minutes);
    public CounterStrikeSourceConfiguration BuyTime(double minutes) => Number("mp_buytime", minutes);
    public CounterStrikeSourceConfiguration FreezeTime(int seconds) => Number("mp_freezetime", seconds);
    public CounterStrikeSourceConfiguration BombTime(int seconds) => Number("mp_c4timer", seconds);
    public CounterStrikeSourceConfiguration StartMoney(int value) => Number("mp_startmoney", value);
    public CounterStrikeSourceConfiguration FriendlyFire(bool enabled) => Toggle("mp_friendlyfire", enabled);
    public CounterStrikeSourceConfiguration AutoTeamBalance(bool enabled) => Toggle("mp_autoteambalance", enabled);
    public CounterStrikeSourceConfiguration TeamLimit(int value) => Number("mp_limitteams", value);
    public CounterStrikeSourceConfiguration AutoKick(bool enabled) => Toggle("mp_autokick", enabled);
    public CounterStrikeSourceConfiguration TeamKillPunishment(bool enabled) => Toggle("mp_tkpunish", enabled);
    public CounterStrikeSourceConfiguration SpawnProtection(int seconds) => Number("mp_spawnprotectiontime", seconds);
    public CounterStrikeSourceConfiguration TimeLimit(int minutes) => Number("mp_timelimit", minutes);
    public CounterStrikeSourceConfiguration WinLimit(int value) => Number("mp_winlimit", value);
    public CounterStrikeSourceConfiguration EnableSourceTv(bool enabled = true) => Toggle("tv_enable", enabled);
    public CounterStrikeSourceConfiguration SourceTvAutoRecord(bool enabled) => Toggle("tv_autorecord", enabled);
    public CounterStrikeSourceConfiguration SourceTvTransmitAll(bool enabled) => Toggle("tv_transmitall", enabled);
    public CounterStrikeSourceConfiguration Logging(bool enabled) => Set("log", enabled ? "on" : "off");
    public CounterStrikeSourceConfiguration LogDetail(int value) => Number("mp_logdetail", value);
    public CounterStrikeSourceConfiguration LogFlush(bool enabled) => Toggle("sv_logflush", enabled);

    public CounterStrikeSourceOptions Build()
    {
        if (_map is null) throw new InvalidOperationException("A map is required.");
        var commands = new Dictionary<string, string>(_commands, StringComparer.Ordinal)
        {
            ["rcon_password"] = _rcon, ["sv_password"] = _password
        };
        return new CounterStrikeSourceOptions(_map, _players, _rcon, _password,
            commands.Select(pair => pair.Key == "log" ? $"log {pair.Value}" : $"{pair.Key} \"{pair.Value}\"").ToArray());
    }
}

public sealed class CounterStrikeSourceOptions
{
    internal CounterStrikeSourceOptions(string map, int maxPlayers, string rconPassword, string password, string[] commands)
    {
        Map = map; MaxPlayers = maxPlayers; RconPassword = rconPassword; Password = password;
        Commands = Array.AsReadOnly(commands);
    }

    public string Map { get; }
    public int MaxPlayers { get; }
    internal string RconPassword { get; }
    internal string Password { get; }
    internal IReadOnlyList<string> Commands { get; }
}