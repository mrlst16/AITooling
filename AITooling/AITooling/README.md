# AITooling

Turns methods into tools an AI model can call. Mark any method with `[AITool]`: a controller
action, or a method on any other class in the app or the projects it references. Each time the
service starts, AITooling reads every marked method and hands a definition of each tool to a
writer you supply, so the stored definitions always match the code.

## Use

```csharp
builder.Services.AddControllers();
builder.Services.AddAITools<MyToolDefinitionWriter>();
```

```csharp
[HttpGet("{id:int}")]
[AITool("GetJob", "Gets one of the caller's jobs, with its quotes.")]
public IActionResult Get(int id) => ...
```

```csharp
public class JobSearch
{
    [AITool("SearchJobs", "Finds open jobs whose description matches the query.")]
    public Task<IReadOnlyList<JobMatch>> SearchAsync(string query, int take = 10, CancellationToken cancellationToken = default) => ...
}
```

```csharp
public class MyToolDefinitionWriter(MyDbContext db) : IToolDefinitionWriter
{
    public async Task WriteAsync(IReadOnlyList<ToolDefinition> definitions, CancellationToken cancellationToken)
    {
        // Save them wherever your app keeps its tools.
    }
}
```

Every definition has the tool's name, description and arguments, each with whether it is required
and its JSON schema. `ToJsonSchema()` gives the arguments as the single JSON schema object that AI
providers take for a tool's arguments. There are two kinds:

- `ApiToolDefinition`, for a controller action: the HTTP method, the route (`jobs/{id}`), and
  whether each argument goes in the path, query or body. Call it over HTTP.
- `MethodToolDefinition`, for any other method: the declaring type's assembly-qualified name, the
  method name, and whether it is static. Call it in process, resolving the type from DI.

A definition serializes to JSON with a `kind` of `api` or `method`, and reads back as the right
type.

## Sending tools to a model

`ToolFormatterFactory.For(provider)` turns definitions into the `tools` value each provider's
request takes:

```csharp
var tools = ToolFormatterFactory.For(AIProvider.OpenAI).Format(definitions);
```

| Provider | Each tool becomes |
| --- | --- |
| `OpenAI` (Chat Completions) | `{ "type": "function", "function": { "name", "description", "parameters" } }` |
| `Claude` (Messages) | `{ "name", "description", "input_schema" }` |
| `Gemini` | one `{ "functionDeclarations": [ { "name", "description", "parametersJsonSchema" } ] }` for all tools |

For another provider, implement `IToolFormatter`; `ToJsonSchema()` gives the arguments.

## Rules

- Call `AddAITools()` in every service that marks tools. `[AITool]` throws if it was never
  called, so the mistake shows at startup or on the first request.
- Tool names use letters, digits, underscores and hyphens, up to 64 characters, and must be unique
  in the service.
- Schemas are built with the app's own MVC JSON settings, so property names match what the API
  reads.
- For an action, only route, query and body parameters are published. Services, headers and form
  fields are left out: the model cannot supply them. For a method, every parameter is published
  except a `CancellationToken`; one with a default value is optional.
- The scan covers the app's assembly, every project in its dependency list and what those
  reference, leaving out .NET and Microsoft assemblies. A worker with no MVC still publishes its
  method tools.
- If the writer fails, the error is logged and the service keeps running.
