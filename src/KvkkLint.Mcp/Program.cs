using KvkkLint.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// stdout is the MCP transport; logs must go to stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddMcpServer(o => o.ServerInfo = new() { Name = "kvkklint", Version = KvkkLint.Core.VersionInfo.Version })
    .WithStdioServerTransport()
    .WithTools([typeof(KvkkLintTools)]);

await builder.Build().RunAsync();
