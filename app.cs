#:property TargetFramework=net11.0
#:property PublishAot=false
#:package Microsoft.Extensions.Hosting@11.0.0
#:package ModelContextProtocol.Extensions.Skills@2.4.0

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Extensions.Skills;
using ModelContextProtocol.Protocol;

#pragma warning disable MCPEXP005 // The MCP Skills extension is experimental.
const string skillMarkdown = """
    ---
    name: release-notes
    description: Write concise release notes from supplied changes, without inventing details.
    ---
    # Release notes

    Use this skill when asked to turn a list of changes into release notes.

    1. Use only facts supplied by the user or available in the current context.
    2. Group relevant changes under Added, Changed, Fixed, and Breaking changes.
    3. Omit empty sections. Describe each change in plain language.
    4. If important details are missing, say so instead of guessing.
    5. Consult examples/release-notes.md for the preferred format.
    """;

const string exampleMarkdown = """
    # Example

    ## Added
    - Export reports as CSV.

    ## Fixed
    - Prevent duplicate notifications.
    """;

var skill = McpServerSkillPackage.Create(
[
    McpServerSkillFile.FromText("SKILL.md", skillMarkdown),
    McpServerSkillFile.FromText("examples/release-notes.md", exampleMarkdown),
]);

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation { Name = "mcp-skills-example", Version = "1.0.0" };
        options.ServerInstructions =
            "For release notes, consider the skill at skill://release-notes/SKILL.md.";
    })
    .WithStdioServerTransport()
    .WithSkillPackages([skill]);

await builder.Build().RunAsync();
#pragma warning restore MCPEXP005
