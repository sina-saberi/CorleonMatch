namespace CorleonMatch.Domain.Matches.Enums;

public enum MapMatchStatus { Pending = 1, InProgress, AwaitingResult, Completed, Aborted }
public enum MatchAttemptStatus { Prepared = 1, Running, Finished, Interrupted, Aborted }
public enum CaptureIntegrity { Unverified = 1, Complete, Partial, Invalid }
public enum MatchArtifactRole { Manifest = 1, Demo, ConsoleLog, NativeLog, ObserverStream }
public enum AnalysisStatus { Pending = 1, Processing, Succeeded, Failed }
