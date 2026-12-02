# 🐳 DotNet-Docker-Sandbox

Lightweight, secure C# wrapper around **Docker Engine API (`Docker.DotNet`)** for compiling and executing untrusted code (C++, Python, Node.js) inside ephemeral, resource-constrained containers.

> Extracted from the code execution engine powering **[Btoan AI Studio](https://ai.btoan.com)**.

## 🛡️ Security & Isolation Mechanisms

* **Network Isolation:** Disables container network interfaces (`NetworkDisabled = true`) to block SSRF and unauthorized outbound requests.
* **Linux `cgroups` Quotas:** Enforces strict ceilings on RAM (`Memory` & `MemorySwap`), CPU cores (`NanoCPUs`), and process counts (`PidsLimit`) to prevent fork bombs and memory exhaustion.
* **Deterministic Timeouts:** Uses linked `CancellationTokenSource` to immediately kill hung processes or infinite loops.
* **Ephemeral Cleanup:** Guarantees container and volume teardown in a `finally` block regardless of execution outcome.

## 🚀 Quick Usage

```csharp
using DotNetDockerSandbox;

var options = new SandboxOptions
{
    MemoryLimitBytes = 128 * 1024 * 1024, // 128 MB
    NanoCpus = 500_000_000,               // 0.5 vCPU
    MaxPids = 64,
    ExecutionTimeout = TimeSpan.FromSeconds(5)
};

await using var executor = new DockerCodeExecutor(options);

var result = await executor.ExecuteAsync(
    image: "python:3.11-alpine",
    command: new[] { "python3", "main.py" },
    hostWorkDir: "./temp_workspace"
);

Console.WriteLine($"Exit: {result.ExitCode} | Time: {result.ElapsedMilliseconds}ms");
Console.WriteLine($"Output:\n{result.StdOut}");
```
