namespace CorleonMatch.Agent.Services;

public sealed record UploadMapStatus(Guid RunId, int MapIndex, int Files, int Confirmed,
    long Bytes, long SentBytes, long FileBytes, string FileName, string State);
