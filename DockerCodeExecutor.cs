using System.Diagnostics;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace DotNetDockerSandbox;

public sealed class DockerCodeExecutor : IAsyncDisposable
{
    private readonly IDockerClient _dockerClient;
    private readonly SandboxOptions _options;

    public DockerCodeExecutor(SandboxOptions? options = null, IDockerClient? dockerClient = null)
    {
        _options = options ?? new SandboxOptions();
        _dockerClient = dockerClient ?? new DockerClientConfiguration().CreateClient();
    }

    public async Task<ExecutionResult> ExecuteAsync(
        string image,
        string[] command,
        string hostWorkDir,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(image);
        ArgumentNullException.ThrowIfNull(command);

        if (!Directory.Exists(hostWorkDir))
        {
            throw new DirectoryNotFoundException($"Workspace directory not found: {hostWorkDir}");
        }

        var stopwatch = Stopwatch.StartNew();

        var container = await _dockerClient.Containers.CreateContainerAsync(new CreateContainerParameters
        {
            Image = image,
            Cmd = command,
            WorkingDir = "/workspace",
            NetworkDisabled = _options.DisableNetwork,
            HostConfig = new HostConfig
            {
                Memory = _options.MemoryLimitBytes,
                MemorySwap = _options.MemoryLimitBytes, // Chặn tràn sang Swap
                NanoCPUs = _options.NanoCpus,
                PidsLimit = _options.MaxPids,
                Binds = new[] { $"{Path.GetFullPath(hostWorkDir)}:/workspace:rw" }
            }
        }, cancellationToken);

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(_options.ExecutionTimeout);

            await _dockerClient.Containers.StartContainerAsync(
                container.ID,
                new ContainerStartParameters(),
                timeoutCts.Token);

            var waitResponse = await _dockerClient.Containers.WaitContainerAsync(
                container.ID,
                timeoutCts.Token);

            using var logStream = await _dockerClient.Containers.GetContainerLogsAsync(
                container.ID,
                tty: false,
                new ContainerLogsParameters
                {
                    ShowStdout = true,
                    ShowStderr = true
                },
                timeoutCts.Token);

            var (stdout, stderr) = await logStream.ReadOutputToEndAsync(timeoutCts.Token);
            stopwatch.Stop();

            return new ExecutionResult(
                ExitCode: waitResponse.StatusCode,
                StdOut: stdout,
                StdErr: stderr,
                IsTimedOut: false,
                ElapsedMilliseconds: stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();

            await _dockerClient.Containers.KillContainerAsync(
                container.ID,
                new ContainerKillParameters(),
                CancellationToken.None);

            return new ExecutionResult(
                ExitCode: -1,
                StdOut: string.Empty,
                StdErr: $"Execution exceeded timeout limit ({_options.ExecutionTimeout.TotalSeconds}s).",
                IsTimedOut: true,
                ElapsedMilliseconds: stopwatch.ElapsedMilliseconds);
        }
        finally
        {
            await _dockerClient.Containers.RemoveContainerAsync(
                container.ID,
                new ContainerRemoveParameters
                {
                    Force = true,
                    RemoveVolumes = true
                },
                CancellationToken.None);
        }
    }

    public ValueTask DisposeAsync()
    {
        _dockerClient.Dispose();
        return ValueTask.CompletedTask;
    }
}
