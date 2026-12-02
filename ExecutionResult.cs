namespace DotNetDockerSandbox;

public sealed record ExecutionResult(
    long ExitCode,
    string StdOut,
    string StdErr,
    bool IsTimedOut,
    long ElapsedMilliseconds
);
