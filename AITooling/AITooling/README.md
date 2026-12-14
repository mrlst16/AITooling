# AITooling

Turns code into tools an AI model can call, and runs a chat that calls them. A tool is a
controller action marked `[AITool]`, or a class that implements `ITool`, marked `[AITool]` and
registered with `AddTool<T>()`. Each time the service starts, AITooling hands a definition of
each tool to a writer you supply, so the stored definitions always match the code.

## Use

```csharp
builder.Services.AddControllers();
builder.Services.AddAITools<MyToolDefinitionWriter>();
builder.Services.AddTool<SearchJobsTool>();
```

```csharp
[HttpGet("{id:int}")]
[AITool("GetJob", "Gets one of the caller's jobs, with its quotes.")]
public IActionResult Get(int id) => ...
```

```csharp
public record SearchJobsArguments(string Query, int Take = 10);

[AITool("SearchJobs", "Finds open jobs whose description matches the query.")]
public class SearchJobsTool(JobSearch search) : Tool<SearchJobsArguments>
{
    protected override Task<string> RunAsync(SearchJobsArguments arguments, CancellationToken cancellationToken) => ...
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
- `LocalToolDefinition`, for an `ITool` class. It runs only in a service that registered the
  class: other services leave it out of the tools they offer.

A definition serializes to JSON with a `kind` of `api` or `local`, and reads back as the right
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
a handler to it that sends the signed-in user's credentials. Local tools run through the `ITool`
registered under their name. A tool this service can't run is never offered to the model.

## Rules

- Call `AddAITools()` in every service that marks tools. `[AITool]` throws if it was never
  called, so the mistake shows at startup or on the first request.
- Tool names use letters, digits, underscores and hyphens, up to 64 characters, and must be unique
  in the service.
- Schemas are built with the app's own MVC JSON settings, so property names match what the API
  reads.
- For an action, only route, query and body parameters are published. Services, headers and form
  fields are left out: the model cannot supply them. For a `Tool<TArguments>`, each property of
  `TArguments` is an argument; a constructor parameter with a default value is optional. An
  `ITool` that doesn't extend `Tool<TArguments>` takes no arguments.
- A worker with no MVC still publishes its registered tools.
- If the writer fails, the error is logged and the service keeps running.
