# MCP skills example

A single-file .NET 11 MCP server that serves an Agent Skill over standard input/output using the [official MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk). No `.csproj` or separate skill files are required.

## Requirements

- .NET 11 SDK (`dotnet --version`).
- Network access to NuGet for the first build.

The app pins `ModelContextProtocol.Extensions.Skills` 2.4.0 and `Microsoft.Extensions.Hosting` 11.0.0 in `app.cs`. The SDK's Skills extension APIs are experimental, and its extension specification is beta.

## Build and run

From the repository directory:

```shell
dotnet build app.cs --verbosity quiet
dotnet run --file app.cs --no-build
```

The second command starts a stdio server, not an interactive chat: it waits for an MCP client to send JSON-RPC messages. Close standard input or stop the process to exit. Build first so the client launch does not mix build output with protocol messages. Server logs go to stderr; stdout is reserved for MCP messages.

For an MCP client that supports stdio servers, a typical configuration is:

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

Replace the path with the absolute path to this checkout's `app.cs`, and build it first as above. On Windows, use an absolute Windows path and escape backslashes in JSON, for example `C:\\path\\to\\app.cs`. Configuration locations and formats vary by client.

## How the skill works

The server creates a `release-notes` skill from two strings in `app.cs`. The SDK parses its `SKILL.md` frontmatter and publishes a manifest containing SHA-256 digests and sizes. It exposes:

- `skills/list` to discover skills and `skills/get` to retrieve a skill's entry.
- `resources/read` for `skill://release-notes/SKILL.md` and `skill://release-notes/examples/release-notes.md`. The files also appear in `resources/list`.

A compatible host discovers the skill, retrieves its entry, reads and verifies the files against the manifest, compares the fetched frontmatter with the entry, and supplies the instructions to its model when appropriate. For example, ask it to write release notes for “added CSV export; fixed duplicate notifications.” The server supplies instructions and an example; it does not run an LLM or generate the release notes itself. Only load skills from servers you trust.

**Client support varies.** A generic MCP client may list/read the resources without understanding the experimental Skills extension or automatically loading them as skills. An MCP resource alone does not ensure the model follows its instructions. A host must explicitly support the extension and the skill-loading workflow; some clients may implement a different skills discovery convention. Check your client's documentation.

## Test the protocol

After building, save the following as `smoke-test.py` outside the repository (Python 3 required) and run it from the repository directory with `python path/to/smoke-test.py`. It starts the server, initializes an MCP session, discovers the skill and reads both resources. The test speaks JSON-RPC directly and does not require an LLM or a skills-aware client.

```python
import hashlib
import json
import subprocess

process = subprocess.Popen(
    ["dotnet", "run", "--file", "app.cs", "--no-build"],
    stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True, encoding="utf-8"
)

def send(method, params=None, request_id=None):
    message = {"jsonrpc": "2.0", "method": method}
    if params is not None:
        message["params"] = params
    if request_id is not None:
        message["id"] = request_id
    process.stdin.write(json.dumps(message) + "\n")
    process.stdin.flush()

def receive(request_id):
    while True:
        line = process.stdout.readline()
        if not line:
            raise RuntimeError("Server exited before responding")
        message = json.loads(line)
        if message.get("id") == request_id:
            if "error" in message:
                raise RuntimeError(message["error"])
            return message["result"]

try:
    send("initialize", {
        "protocolVersion": "2025-11-25",
        "capabilities": {},
        "clientInfo": {"name": "skills-smoke-test", "version": "1.0"}
    }, 1)
    result = receive(1)
    assert "io.modelcontextprotocol/skills" in result["capabilities"]["extensions"]
    send("notifications/initialized")

    send("skills/list", {}, 2)
    skills = receive(2)["skills"]
    uri = "skill://release-notes/SKILL.md"
    assert any(skill["uri"] == uri for skill in skills)

    send("skills/get", {"uri": uri}, 3)
    skill = receive(3)["skill"]
    assert skill["frontmatter"]["name"] == "release-notes"
    assert len(skill["resources"]) == 2
    for request_id, resource in enumerate(skill["resources"], 4):
        send("resources/read", {"uri": resource["uri"]}, request_id)
        content = receive(request_id)["contents"][0]["text"].encode("utf-8")
        assert len(content) == resource["size"]
        assert "sha256:" + hashlib.sha256(content).hexdigest() == resource["digest"]
        print("Verified", resource["uri"])
finally:
    process.stdin.close()
    process.wait(timeout=10)
```

This smoke test checks the manifest's size and digest for both text resources; a production host must also parse and compare the fetched frontmatter before loading the skill, as described in the [SDK Skills documentation](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/skills/skills.html).
