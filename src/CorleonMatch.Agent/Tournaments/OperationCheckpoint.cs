using CorleonMatch.Realtime.Contracts.Models;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Agent.Tournaments;

/// <summary>Persists an in-progress map reset and its previous attempt closure.</summary>
internal sealed record MapReset(Guid AttemptId, ServerEvidence Initial, [property: System.Text.Json.Serialization.JsonPropertyName("previousServerClosed")] bool PreviousAttemptClosed = false);

/// <summary>Durable recovery state; serialized member names and defaults must remain backward compatible.</summary>
internal sealed record OperationCheckpoint(Guid RunId,string Owner,string Origin,string Installation,AgentTournamentDetail Detail,int ReportSequence,bool Stopped=false,string EndPhase="Stopped",ServerEvidence? LastEvidence=null,int? PendingMapIndex=null,bool LaunchAttempted=false,int? OfficialStartMapIndex=null,ServerEvidence? LastServerEvidence=null,ObserveTournamentRunCommand? PendingObservation=null,int? RequestedStartMapIndex=null,int[]? WarmupMaps=null,int[]? HalftimeMaps=null,string[]? AbsentPlayers=null,Guid? LogAttemptId=null,MapReset? PendingReset=null,int? OfficialMapIndex=null,int? PendingOfficialMapIndex=null);
