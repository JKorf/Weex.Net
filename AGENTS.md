# Working on Weex.Net

The [Weex.Net skill](.claude/skills/weex-net/SKILL.md) owns consumer guidance. [llms.txt](llms.txt) is its discovery index. This file describes repository development.

## Layout and implementation

- [Public client interfaces](Weex.Net/Interfaces/Clients) and [client implementations](Weex.Net/Clients): spot/futures REST, sockets, V1 compatibility, and Shared API V2 adapters.
- [Models and options](Weex.Net/Objects), [enums](Weex.Net/Enums), and [converters](Weex.Net/Converters): wire models, configuration, enum mappings, and JSON source-generation metadata.
- [DI extensions](Weex.Net/ExtensionMethods), [local order books](Weex.Net/SymbolOrderBooks), [tests](Weex.Net.UnitTests), and [examples](Examples/README.md).

Follow neighboring endpoints for request construction, signing, validation, result handling, cancellation, nullable annotations, and XML documentation. Use `ConfigureAwait(false)` on library awaits as required by the analyzer. Update public interfaces with implementations, wire models with serialization metadata, and Shared API adapters with accurate capability options. Add or adjust relevant request/response fixtures when changing endpoint behavior. Preserve native distinctions between spot, regular futures orders, conditional orders, and TP/SL workflows.

Maintain compatibility across the target frameworks in the [project](Weex.Net/Weex.Net.csproj). Do not change unrelated package versions, release settings, or generated output.

## Build and validation

Use the SDK configured by [CI](.github/workflows/dotnet.yml). Debug normally builds only `netstandard2.0` and `net11.0`; the test project targets `net9.0`, so include all frameworks for solution/test builds:

```powershell
dotnet restore Weex.Net.sln -p:BuildAllFrameworks=true
dotnet build Weex.Net.sln --no-restore -p:BuildAllFrameworks=true
dotnet test Weex.Net.UnitTests/Weex.Net.UnitTests.csproj --no-build -p:BuildAllFrameworks=true --filter "FullyQualifiedName~AiExampleCompileTests"
```

The documentation test compiles standalone examples as console programs without running their exchange operations. Run relevant fixture tests for implementation changes. Live REST/socket integration tests have their own `Run` gates; shared REST integration tests use `ManualRun` or `INTEGRATION=1`. Do not enable them for documentation validation.

Validate all distributable frameworks and package contents:

```powershell
dotnet build Weex.Net/Weex.Net.csproj -c Release -p:BuildAllFrameworks=true
dotnet pack Weex.Net/Weex.Net.csproj -c Release --no-build
dotnet build Examples/Examples.sln
```

Compile changed skill snippets with the local project. Building example projects does not execute their requests; running trading examples can change live account state.

## Implementation conventions

REST and WebSocket clients expose `FuturesApi`, `SpotApi`. Route REST methods to the matching topic (`Account`, `ExchangeData`, `Trading`) where available.

- Use CRLF line endings.
- Use `IEnumerable<T>` for collection inputs and arrays (`T[]`) for collection outputs and model properties. Preserve existing public signatures.
- Use `SharedApi` for new shared capabilities. Preserve `SharedClient` compatibility. Verify capability support, trading modes and parameter rules against each native implementation.
- Register new wire types in [WeexSourceGenerationContext](Weex.Net/Converters/WeexSourceGenerationContext.cs).
- Extend [RestRequestTests](Weex.Net.UnitTests/RestRequestTests.cs) and the matching [endpoint fixtures](Weex.Net.UnitTests/Endpoints/) when REST behavior changes.
- Extend [SocketSubscriptionTests](Weex.Net.UnitTests/SocketSubscriptionTests.cs) and the matching [subscription fixtures](Weex.Net.UnitTests/Subscriptions/) for stream changes.

## Naming

Use these terms for new public C# names when they describe the same concept. Preserve Weex's exact field names and values in JSON mappings, requests, and XML documentation.

| Weex term | Library term |
| --- | --- |
| Market or Instrument | Symbol |
| Currency | Asset |
| Amount or Size (when Size denotes a quantity) | Quantity |
| Chain | Network |
| Execution or Fill | Trade |
| Commission | Fee |

## Enums

- Use an enum for a bounded set of strings or integers that represent categories or states.
- Use `string` for open-ended network names in parameters and models. Preserve the exact spelling and casing because supported networks change frequently.
- Annotate the enum with `[JsonConverter(typeof(EnumConverter<ENUMTYPE>))]`, replacing `ENUMTYPE` with the enum's name.
- Map each member with `[Map("STRINGORINTVALUE")]`. Quote integer codes too, for example `[Map("1")]`.
- Write each member's XML summary as `["<c>JSONVALUE</c>"] VALUEDESCRIPTION`. Use the exact mapped value, including casing.

## Models

- Use `int` or `long` for whole numbers. Choose the type that covers the field's maximum range.
- Use `DateTime` for timestamps, including those encoded as integers.
- Use `decimal` for any numeric field that can have a fractional part, even when the API sends it as a JSON string.
- Use nullable annotations (`?`) for response properties that may be null, omitted, or empty. A count can usually be non-nullable because zero is a valid count. Use `decimal?` for `LastTradePrice` when no trade price is available, since zero would represent an actual price.
- Use `ArrayConverter<T>` when a JSON array represents a single C# object. Map each position with `[ArrayProperty(index)]`, as in [WeexKline.cs](Weex.Net/Objects/Models/WeexKline.cs).
- Write each property's XML summary as `["<c>JSONVALUE</c>"] VALUEDESCRIPTION`, using the JSON field name for `JSONVALUE`.

## Endpoints

Keep API-wide serialization defaults in [WeexExchange](Weex.Net/WeexExchange.cs). Build parameters with `new Parameters(WeexExchange._parameterSerializationSettings)`. The defaults use decimals encoded as strings and Unix milliseconds as strings.

Pass typed values directly to `parameters.Add`. Override serialization when adding a field only if its wire format differs from the applicable defaults.

Make optional API parameters nullable and default them to `null`. End every endpoint signature with `CancellationToken ct = default` and forward `ct` to the underlying call.

Keep parameters in this order, skipping groups that do not apply.

1. Symbol type or product category
2. Symbol
3. ID filters
4. Other value filters
5. Timestamp filters
6. Limit, offset, and other pagination filters
7. Cancellation token

Use `/// <inheritdoc />` on the concrete method. Document the REST interface method with the following template. Include one `<param>` per parameter in signature order, using the C# parameter name in `name` and the exact API field name in `<c>`.

```csharp
/// <summary>
/// ENDPOINT DESCRIPTION
/// <para>
/// Docs:<br />
/// <a href="ENDPOINTDOCUMENTATIONURL" /><br />
/// Endpoint:<br />
/// ENDPOINTMETHOD ENDPOINTPATH<br />
/// </para>
/// </summary>
/// <param name="type">["<c>JSONFIELDNAME</c>"] PARAMETERDESCRIPTION</param>
/// <param name="ct">Cancellation token</param>
```

For WebSocket subscriptions, document the native stream pattern in the endpoint block. Document callback parameters, cancellation and the returned subscription for streams.

## Documentation ownership

Keep API routing in `.claude/skills/weex-net/references/api-surfaces.md`, focused consumer snippets in `references/usage.md`, and distinct execution considerations in `references/safety.md`. `SKILL.md` routes to those references, `CLAUDE.md` imports this file, and `llms.txt` is a short link index.

Pack `.claude/skills/**` under `skills/` without appending `%(RecursiveDir)`. Inspect the NuGet archive for exactly five skill files under `skills/weex-net/`, matching source bytes. Validate relative links and heading anchors. Label repository-source/example links inside the skill as checkout-only so the packaged skill remains usable independently.
