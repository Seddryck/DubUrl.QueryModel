using NUnit.Framework;

namespace DubUrl.QueryModel.Testing;

public class ModelTests
{
    private static readonly Column Amount = new("amount");
    private static readonly Parameter Threshold = new("threshold");
    private static readonly Comparison Greater = new(Amount, ComparisonOperator.GreaterThan, Threshold);

    [Test]
    public void CallsHaveOrderedStructuralEquality()
    {
        Expression[] args = [new Call(Function.Lower, new Column("name", "a.b"))];
        var call = new Call(Function.Upper, args);
        args[0] = Amount;
        var expected = new Call(Function.Upper, new Call(Function.Lower, Column.FromParts(["a.b", "name"])));
        Assert.That(call, Is.EqualTo(expected));
        Assert.That(call.GetHashCode(), Is.EqualTo(expected.GetHashCode()));
        Assert.That(call.Arguments, Is.Not.InstanceOf<IList<Expression>>());
        Assert.That(new Column("a.b"), Is.Not.EqualTo(new Column("b", "a")));
        var function = Function.ForProvider("SqlServer", "Upper");
        Assert.That(function, Is.Not.EqualTo(Function.Upper));
        Assert.That(new Call(function, Amount, Threshold), Is.Not.EqualTo(new Call(function, Threshold, Amount)));
    }

    [Test]
    public void LiteralAndParameterIdentity()
    {
        Assert.That(new Literal(typeof(int), null), Is.Not.EqualTo(new Literal(typeof(string), null)));
        Assert.That(Literal.From(100), Is.Not.EqualTo(Literal.From(100m)));
        Assert.That(Greater.Right, Is.EqualTo(new Parameter("threshold")));
        Assert.Throws<ArgumentException>(() => Literal.From(new byte[] { 1 }));
        Assert.Throws<ArgumentException>(() => new Literal(typeof(decimal), 100));
        Assert.Throws<ArgumentException>(() => new Call(Function.Upper));
        Assert.Throws<ArgumentException>(() => new Call(Function.Lower, [null!]));
        Assert.Throws<ArgumentException>(() => new Parameter(" "));
        Assert.Throws<ArgumentException>(() => new Column("x", ""));
        Assert.Throws<ArgumentException>(() => Column.FromParts([]));
        Assert.Throws<ArgumentException>(() => Function.ForProvider(" ", "Upper"));
    }

    [Test]
    public void GroupingAndUnknownSurviveProjection()
    {
        var equals = new Comparison(new Call(Function.Upper, new Column("name")), ComparisonOperator.Equal, Literal.From("A"));
        var missing = new NullTest(Amount);
        var either = new Logical(Greater, LogicalOperator.Or, missing);
        var grouped = new Logical(equals, LogicalOperator.And, either);
        Assert.That(grouped, Is.Not.EqualTo(new Logical(new Logical(equals, LogicalOperator.And, Greater), LogicalOperator.Or, missing)));
        Assert.That(new Projection(new Not(Greater)), Is.Not.EqualTo(new Projection(new Not(new IsTrue(Greater)))));
        foreach (var op in Enum.GetValues<ComparisonOperator>())
            Assert.That(new Comparison(Amount, op, new Column("max")).Operator, Is.EqualTo(op));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Comparison(Amount, (ComparisonOperator)99, Amount));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Logical(Greater, (LogicalOperator)99, Greater));
        Assert.Throws<ArgumentNullException>(() => new Not(null!));
        Assert.Throws<ArgumentNullException>(() => new NullTest(null!, NullOperator.IsNotNull));
    }

    [Test]
    public void SelectKeepsUnquotedSourceAndProjectionOrder()
    {
        var source = new NamedSource(new ObjectName("c.t", "sales", "db", "catalog"), "customer");
        Projection[] columns = [new(new Column("id", "customer"), "key"), new(new Call(Function.Upper, new Column("name", "customer")), "normalized")];
        var select = new SelectQuery(source, columns, Greater);
        columns[0] = new(Amount);
        Assert.That(select.Projections.Select(p => p.Alias), Is.EqualTo(new[] { "key", "normalized" }));
        Assert.That(select.Projections, Is.Not.InstanceOf<IList<Projection>>());
        Assert.That(select.Source.Identity.Name, Is.EqualTo("c.t"));
        Assert.That(select.Filter, Is.SameAs(Greater));
        Assert.That(new SelectQuery(source, [new(Amount)]).Filter, Is.Null);
        Assert.Throws<ArgumentNullException>(() => new SelectQuery(null!, columns));
        Assert.Throws<ArgumentException>(() => new SelectQuery(source, []));
        Assert.Throws<ArgumentException>(() => new SelectQuery(source, [null!]));
        Assert.Throws<ArgumentException>(() => new Projection(Amount, " "));
        Assert.Throws<ArgumentException>(() => new NamedSource(new ObjectName("x"), ""));
    }

    [Test]
    public void MembershipAndRegexKeepNullPolicy()
    {
        var input = new Call(Function.Upper, new Column("name"));
        Literal[] values = [Literal.From(null), Literal.From("A")];
        var condition = new Membership(input, values, NullMembership.MatchNull);
        values[1] = Literal.From("B");
        Assert.That(condition.Values[1].Value, Is.EqualTo("A"));
        Assert.That(new Membership(input, [values[0]], NullMembership.MatchNull).Values, Has.Count.EqualTo(1));
        Assert.Throws<ArgumentException>(() => new Membership(input, []));
        Assert.Throws<ArgumentException>(() => new Membership(input, values));
        Assert.Throws<ArgumentException>(() => new Membership(input, [Literal.From(1), Literal.From("A")]));
        Assert.That(new RegexMatch(input, "A"), Is.Not.EqualTo(new RegexMatch(input, "A", RegexNulls.RejectNull)));
    }

    [Test]
    public void TemplatePredicates()
    {
        var call = new Call(Function.Lower, new Column("name"));
        Assert.That(new NullSafeEquals(call, Threshold).Right, Is.EqualTo(Threshold));
        Assert.That(new LikeIgnoreCase(call, "!!_%!%!_").Pattern, Is.EqualTo("!!_%!%!_"));
        Assert.That(new JsonPathExists(Threshold, "$.records[0]").Operand, Is.SameAs(Threshold));
        Assert.Throws<ArgumentException>(() => new JsonPathExists(call, "$[00]"));
        Assert.Throws<ArgumentException>(() => new LikeIgnoreCase(call, "abc!"));
        Assert.Throws<ArgumentException>(() => new LikeIgnoreCase(call, "!x"));
        var window = new WithinLast(Amount, 1, TimeUnit.Years, new DateTimeOffset(2024, 3, 1, 1, 0, 0, TimeSpan.FromHours(2)));
        Assert.That(window.AsOf.Offset, Is.EqualTo(TimeSpan.Zero));
        Assert.That(window.Start, Is.EqualTo(new DateTimeOffset(2023, 2, 28, 23, 0, 0, TimeSpan.Zero)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WithinLast(Amount, int.MaxValue, TimeUnit.Hours, window.AsOf));
    }

    [Test]
    public void AnalyticalReferencesRetainContext()
    {
        string[] names = ["Fiscal.Calendar", "Month]"];
        var member = new MdxMember(names);
        names[0] = "changed";
        Assert.That(member, Is.EqualTo(new MdxMember(["Fiscal.Calendar", "Month]"])));
        Assert.That(member, Is.Not.EqualTo(new MdxMember(["Fiscal", "Calendar", "Month]"])));
        Assert.Throws<ArgumentException>(() => new MdxMember([]));
        Assert.Throws<ArgumentException>(() => new MdxMember([""]));
        Assert.Throws<ArgumentException>(() => new MdxMember([null!]));
        Expression[] references = [new DaxColumn("Sales", "Amount"), new DaxMeasure("Amount", "Sales"), member, new Column("Amount", "Sales")];
        Assert.That(references.Select(r => new Comparison(r, ComparisonOperator.GreaterThan, Threshold)).Distinct().Count(), Is.EqualTo(4));
    }
}
