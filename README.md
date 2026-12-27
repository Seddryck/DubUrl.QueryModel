# DubUrl.QueryModel

Build immutable expressions, predicates and single-source queries without a parser, schema, connection or provider. The package targets .NET 8, 9 and 10 and has zero NuGet or project dependencies.

```csharp
using DubUrl.QueryModel;

var amount = new Column("amount", "customer");
var threshold = new Parameter("threshold");
var comparison = new Comparison(amount, ComparisonOperator.GreaterThan, threshold);
var matches = new IsTrue(comparison);
var query = new SelectQuery(
    new NamedSource(new ObjectName("customers", "sales"), "customer"),
    [
        new Projection(new Column("id", "customer"), "id"),
        new Projection(new Call(Function.Upper, new Column("name", "customer")), "normalized"),
        new Projection(matches, "matches")
    ],
    matches);
```

Supply parameter values to the consumer separately. A renderer may allocate several physical occurrences for a single logical name. A column's parts are raw names in order. `new Column("a.b")` is one identifier. `Column.FromParts(["a", "b"])` has two. Source aliases are separate from catalog, database, schema and object names.

## Semantics

Records compare by node type and value. Ordered collections compare element by element and are copied at construction. Names use ordinal case-sensitive string equality. Literals use their declared CLR type and its value equality, so 1 and 1m differ. DateTimeOffset equality compares instants. Use `new Literal(typeof(decimal), null)` for a typed null and `Literal.From(null)` for an untyped null.

Supported scalars are string, char, bool, byte, sbyte, short, ushort, int, uint, long, ulong, decimal, double, float, Guid, DateOnly, TimeOnly, DateTime, DateTimeOffset and TimeSpan. Mutable objects, arrays and arbitrary structs are rejected. Only an untyped null uses object. A provider can further limit supported types.

Upper, Lower, Trim and Length are unary portable identities. Use `Function.ForProvider` for operations with provider-specific meaning. Names never grant permission to execute SQL. A consumer must resolve or reject every operation.

Ordinary comparisons preserve unknown. WHERE keeps only true rows, while a SQL CHECK can also accept unknown. `IsTrue` turns unknown into false before projection or negation. Membership requires a nonempty list of compatible literals and explicit MatchNull for null entries. Regex checks distinguish AllowNull and RejectNull. The template nodes retain null-safe equality, simple JSON paths, case-insensitive patterns with ! escapes, and UTC windows with inclusive starts and exclusive ends. Months and years clamp to the last valid calendar day.

## Portable scalar operations

```csharp
var total = new Arithmetic(
    new Arithmetic(new Column("amount"), ArithmeticOperator.Add, Literal.From(5m)),
    ArithmeticOperator.Multiply, Literal.From(2m));
var price = new ScalarConversion(new Column("raw"), ScalarType.Text, ScalarType.Decimal);
var year = new Extract(new Column("created"), DatePart.Year);
var prefix = new TextMatch(new Call(Function.Trim, new Column("name")),
    TextMatchOperator.StartsWith, new Parameter("search"), TextComparison.IgnoreCase);
```

- Arithmetic preserves grouping and operand order. Null propagates. Division is fractional and a zero divisor returns null. Precision, rounding and overflow follow the engine's numeric types. Use values in range and exactly representable results when comparing across engines. A renderer without fractional division must reject it.
- `Conditional` selects its first value only for a true predicate. Use compatible types for the two branches. This allows a translator to express a fallback for a null input.
- Trim removes leading and trailing spaces, tabs and line breaks. Length includes trailing spaces. Both propagate null. Length counts Unicode characters according to the engine's character model. For example, `" a "` has length 3 before trimming and 1 afterwards. Supplementary characters may use two UTF-16 code units. Casing beyond ASCII depends on the engine's Unicode support.
- TextMatch treats the entire search string literally, including `%`, `_` and `!`. An empty search matches every non-null text. Null yields unknown. Require case-sensitive matching or opt into case folding. For example, `"A_1"` contains `"a_"` only in ignore-case mode. The database's Unicode folding rules apply. Engines which collapse empty text to null cannot distinguish these inputs.
- Extract returns an integer Gregorian year, month (1–12), day of month (1–31), hour (0–23), minute or second (0–59). Discard fractional seconds. Null propagates. Use the clock represented by the stored value. For example, the day of `2024-02-29T00:00:00+02:00` is 29, even though its UTC day is 28. Reject offset extraction when the stored offset is unavailable.
- ScalarConversion declares both types and never accepts a SQL type name. Text can target a signed 32-bit integer, a decimal, a Boolean (true/false or 1/0), or an ISO date, time or local date-time. Use a period as the decimal separator and no grouping. Invalid or out-of-range values and null yield null. For example, `"12.5"` converts to a decimal and `"abc"` does not. Use at most 18 integral and 10 fractional digits for portable decimals. Decimal to integer truncates toward zero. Zero maps to false, other numbers to true. Booleans map to 1/0 or True/False. Integers can also become text or decimal, and date-time can become date or time. Check `ScalarConversion.Supports` for the model's pairs. Dialects must report unsupported conversions explicitly.

The model is immutable and does not infer a column's type. The caller validates declared types before building the tree. Numeric limits, Unicode behavior and conversion support must be checked against the target provider.

## Analytical contexts

A comparison can use `new DaxColumn("Sales", "Amount")`, `new DaxMeasure("Amount", "Sales")` or `new MdxMember(["Fiscal.Calendar", "Month]"])`. A DAX column needs row context, while a measure evaluates in filter context. MDX segments identify a member in tuple and cube context. A slicer changes that context. Translating it to a relational WHERE would change its meaning. Only the scalar comparison structure is shared. ADOMD handles escaping, discovered captions and connections.

## Expressif example

The [executable example](samples/Threshold.cs) models the analyzed expression `.amount | greater-than(100)`. Expressif binds record::field to a declared numeric field and lowers numeric::is-greater-than to an explicit truth test over a comparison. The threshold 100 stays in the ordered bindings. DubUrl renders the same expression with the SQL Server or PostgreSQL connector. SQL Server uses CASE for projected Boolean values. PostgreSQL supports Boolean projection directly.

| amount | ordinary comparison | matches | NOT matches |
| --- | --- | --- | --- |
| 99 | false | false | true |
| 100 | false | false | true |
| 101 | true | true | false |
| null | unknown | false | true |

The [Expressif translator tests](https://github.com/Seddryck/Expressif.Sql/tree/main/Expressif.Sql.Testing) verify canonical translation. [Provider contract tests](https://github.com/Seddryck/DubUrl.Providers/blob/main/QA/DubUrl.Provider.QA/Query/QueryModelContract.cs) verify execution independently.

## Build and verify

Use the stable .NET 10 SDK, the .NET 8 and 9 runtimes and PowerShell 7. From the repository root run

```powershell
dotnet build -c Release
dotnet test -c Release --no-build
dotnet pack DubUrl.QueryModel -c Release --no-build -o artifacts/feed
./build/Verify-Package.ps1 -Package artifacts/feed/DubUrl.QueryModel.0.2.0.nupkg -TestGuards
```

The check inspects evaluated references for each target, the restore graph and the package manifest and payload. It restores only the local package in an isolated consumer, checks the graph and runs the example for each target. Negative fixtures inject a private package reference, a project reference, a manifest dependency and a second assembly.

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the release decisions and contribution process. Licensed under [Apache 2.0](LICENSE).
