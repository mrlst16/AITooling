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

## Chatting with tools

`ChatbotBase.SendAsync` runs one turn: it calls the model, runs the tools the model asks for,
sends back their results, and repeats until the model answers. After `MaxToolRounds` rounds the
model is asked once more with no tools, so it has to answer. The tools come from your
`IToolProvider`, for example the ones the signed-in user may use, and only those can run;
when a tool throws, the model reads back `Error: <message>`.

To handle the exceptions AITooling catches, implement `IAIToolingExceptionHandlerFactory` and
register it with `AddAIToolingExceptionHandlerFactory<TFactory>()`. Its `For(ExceptionSource)`
returns the `IAIToolingExceptionHandler` for each place: `ToolCall`, `ModelCall`, `ToolScan` or
`DefinitionWrite`. Return the same handler for all of them, or null to leave one unhandled.

```csharp
services.AddToolRunner()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri("https://my-api/"));
services.AddChatbot<OpenAIChatbot, MyToolProvider>(o =>
{
    o.ApiKey = "...";
    o.Model = "gpt-5.4-mini";
});

var result = await chatbot.SendAsync(
    new ChatRequest(history.Append(ChatMessage.FromUser(text)).ToList(), instructions),
    cancellationToken);
// Save result.Added to carry the conversation on.
// result.Complete is false when the answer was cut off, refused or blocked.
```

| Chatbot | API |
| --- | --- |
| `OpenAIChatbot` | Chat Completions |
| `ClaudeChatbot` | Messages |
| `GeminiChatbot` | `generateContent` |

For another provider, subclass `ChatbotBase` and fill in `Endpoint`, `Authorize`,
`FormatTools`, `BuildRequest` and `ParseResponse`.

`ToolRunner` runs the calls. API tools go through the `ToolRunner.ApiClientName` HttpClient; add
a handler to it that sends the signed-in user's credentials. Method tools run in process: an
instance method's class comes from DI, or is created with its dependencies.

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
