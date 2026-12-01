# MCP skills example

A single-file .NET 11 MCP server that serves an Agent Skill over standard input/output using the [official MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk). No `.csproj` or separate skill files are required.

## Requirements

- .NET 11 SDK (`dotnet --version`).
- Network access to NuGet for the first build.

The app pins `ModelContextProtocol.Extensions.Skills` 2.4.0 and `Microsoft.Extensions.Hosting` 11.0.0 in `app.cs`. The SDK's Skills extension APIs are experimental, and its extension specification is beta.

## Run the server

From the repository directory:

```shell
dotnet run app.cs
```

This starts a stdio server, not an interactive chat: it waits for MCP JSON-RPC messages on standard input and writes responses to standard output. Server logs go to stderr. Press Ctrl+C to stop it.

## Connect an MCP application

This server uses **stdio**, not HTTP: an MCP application starts and communicates with its own server process. It cannot connect to a process already running in a separate terminal. Stop the manual `dotnet run app.cs` process before configuring your application.

1. Build the app from the repository directory:

   ```shell
   dotnet build app.cs --verbosity quiet
   ```

2. Add a stdio server to your MCP application's configuration. For applications using the common `mcpServers` JSON format:

   ```json
   {
    "mcpServers": {
      "skills-example": {
        "command": "dotnet",
        "args": ["run", "--file", "/absolute/path/to/app.cs", "--no-build"]
      }
    }
   }
   ```

   Replace the path with the absolute path to this checkout's `app.cs`. On Windows, escape backslashes in JSON, for example `C:\\path\\to\\app.cs`. The application must be able to find `dotnet` on its PATH. Configuration locations and formats vary by application.

3. Restart or reload the MCP application and enable the server if required. The application launches `dotnet` itself; `--no-build` prevents build output from interfering with the MCP protocol on stdout. Rebuild after changing `app.cs` or its dependencies.

To try it, ask a skills-compatible application to write release notes for “added CSV export; fixed duplicate notifications.” A client that supports MCP resources but not the Skills extension can instead browse or read the resources explicitly; it may not automatically apply their instructions.

## How the skill works

The server creates a `release-notes` skill from two strings in `app.cs`. The SDK parses its `SKILL.md` frontmatter and publishes a manifest containing SHA-256 digests and sizes. It exposes:

- `skills/list` to discover skills and `skills/get` to retrieve a skill's entry.
- `resources/read` for `skill://release-notes/SKILL.md` and `skill://release-notes/examples/release-notes.md`. The files also appear in `resources/list`.

A compatible host discovers the skill, retrieves its entry, reads and verifies the files against the manifest, compares the fetched frontmatter with the entry, and supplies the instructions to its model when appropriate. For example, ask it to write release notes for “added CSV export; fixed duplicate notifications.” The server supplies instructions and an example; it does not run an LLM or generate the release notes itself. Only load skills from servers you trust.

**Client support varies.** A generic MCP client may list/read the resources without understanding the experimental Skills extension or automatically loading them as skills. An MCP resource alone does not ensure the model follows its instructions. A host must explicitly support the extension and the skill-loading workflow; some clients may implement a different skills discovery convention. Check your client's documentation.

See the [SDK Skills documentation](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/skills/skills.html) for host-side verification and loading.
