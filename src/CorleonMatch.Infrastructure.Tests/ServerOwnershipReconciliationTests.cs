using System.Text.Json;
using CorleonMatch.Agent.GameServer;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class ServerOwnershipReconciliationTests
{
    [Fact]
    public void MissingOrEmptyMarkersDoNotRequireReconciliation()
    {
        using var installation = new Installation();
        Assert.Null(ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        Assert.False(File.Exists(installation.Marker));
        File.WriteAllText(installation.Marker, "");
        Assert.Null(ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
    }

    [Fact]
    public void ArchivePreservesMarkerConfigurationAndCaptureFilesBeforeReleasingLease()
    {
        using var installation = new Installation();
        var id = Guid.NewGuid();
        var original = installation.WriteMarker(id);
        var configuration = installation.Configuration(id);
        File.WriteAllText(configuration, "private test configuration");
        var capture = Path.Combine(installation.Root, "recorded.dem");
        File.WriteAllText(capture, "retained capture");
        Assert.Equal(id, ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        var archive = ServerOwnershipReconciliation.ArchiveStopped(installation.Root, id);
        Assert.Equal(original, File.ReadAllText(Path.Combine(archive, "server.lock")));
        Assert.Equal("private test configuration", File.ReadAllText(Path.Combine(archive, Path.GetFileName(configuration))));
        Assert.False(File.Exists(configuration));
        Assert.Equal(0, new FileInfo(installation.Marker).Length);
        Assert.Equal("retained capture", File.ReadAllText(capture));
    }

    [Fact]
    public void OwnershipChangesBetweenReadAndArchiveAreRejectedWithoutClearingAnything()
    {
        using var installation = new Installation();
        var old = Guid.NewGuid();
        installation.WriteMarker(old);
        Assert.Equal(old, ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        var changed = installation.WriteMarker(Guid.NewGuid());
        Assert.Throws<InvalidOperationException>(() => ServerOwnershipReconciliation.ArchiveStopped(installation.Root, old));
        Assert.Equal(changed, File.ReadAllText(installation.Marker));
        Assert.False(Directory.Exists(Path.Combine(installation.Root, ".corleon-aborted")));
    }

    [Fact]
    public void ALeaseHeldByAnotherAgentCannotBeReadOrArchived()
    {
        using var installation = new Installation();
        var id = Guid.NewGuid();
        installation.WriteMarker(id);
        using var lease = new FileStream(installation.Marker, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.Throws<IOException>(() => ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        Assert.Throws<IOException>(() => ServerOwnershipReconciliation.ArchiveStopped(installation.Root, id));
        Assert.NotEqual(0, lease.Length);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"TournamentId\":\"invalid\"}")]
    [InlineData("{\"TournamentId\":\"00000000-0000-0000-0000-000000000000\"}")]
    public void InvalidOwnershipCannotBeArchived(string marker)
    {
        using var installation = new Installation();
        File.WriteAllText(installation.Marker, marker);
        Assert.Throws<InvalidDataException>(() => ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        Assert.Throws<InvalidDataException>(() => ServerOwnershipReconciliation.ArchiveStopped(installation.Root, Guid.NewGuid()));
        Assert.Equal(marker, File.ReadAllText(installation.Marker));
    }

    [Fact]
    public void OversizedOwnershipCannotBeReadOrArchived()
    {
        using var installation = new Installation();
        var marker = new string('x', 16385);
        File.WriteAllText(installation.Marker, marker);
        Assert.Throws<InvalidDataException>(() => ServerOwnershipReconciliation.ReadPreviousTournament(installation.Root));
        Assert.Throws<InvalidDataException>(() => ServerOwnershipReconciliation.ArchiveStopped(installation.Root, Guid.NewGuid()));
        Assert.Equal(marker, File.ReadAllText(installation.Marker));
    }

    [Fact]
    public void AnAlreadyMissingConfigurationDoesNotPreventArchivingTheMarker()
    {
        using var installation = new Installation();
        var id = Guid.NewGuid();
        var original = installation.WriteMarker(id);
        var archive = ServerOwnershipReconciliation.ArchiveStopped(installation.Root, id);
        Assert.Equal(original, File.ReadAllText(Path.Combine(archive, "server.lock")));
        Assert.Equal(0, new FileInfo(installation.Marker).Length);
    }

    private sealed class Installation : IDisposable
    {
        public string Root { get; } = Directory.CreateTempSubdirectory("corleon-ownership-test-").FullName;
        public string Marker => Path.Combine(Root, ".corleon-server.lock");
        public Installation() => Directory.CreateDirectory(Path.Combine(Root, "cstrike", "cfg"));
        public string Configuration(Guid id) => Path.Combine(Root, "cstrike", "cfg", $"corleon_{id:N}.cfg");
        public string WriteMarker(Guid id)
        {
            var marker = JsonSerializer.Serialize(new { TournamentId = id, Phase = "StartIntent", Port = 27015 });
            File.WriteAllText(Marker, marker);
            return marker;
        }
        public void Dispose() => Directory.Delete(Root, true);
    }
}
