namespace DotNetDockerSandbox;

public sealed record SandboxOptions
{
    /// <summary>
    /// Giới hạn RAM tối đa cho container (Mặc định: 128 MB).
    /// </summary>
    public long MemoryLimitBytes { get; init; } = 128 * 1024 * 1024;

    /// <summary>
    /// Giới hạn CPU tính theo NanoCPUs (Mặc định: 0.5 CPU core).
    /// </summary>
    public long NanoCpus { get; init; } = 500_000_000;

    /// <summary>
    /// Giới hạn số lượng tiến trình tối đa để chống fork bomb (Mặc định: 64).
    /// </summary>
    public long MaxPids { get; init; } = 64;

    /// <summary>
    /// Thời gian chạy tối đa trước khi ép buộc kill container (Mặc định: 10 giây).
    /// </summary>
    public TimeSpan ExecutionTimeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Chặn toàn bộ truy cập mạng từ bên trong container (Mặc định: true).
    /// </summary>
    public bool DisableNetwork { get; init; } = true;
}
