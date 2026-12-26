using System.Text.Json.Serialization;
using CorleonMatch.Realtime.Contracts.Commands;

namespace CorleonMatch.Application.Agent.Operations;

internal sealed record OperationalMapScore(int MapIndex, int Alpha, int Bravo, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<SessionPlayerScore>? Players = null);
