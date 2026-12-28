using NUnit.Framework;

namespace DubUrl.QueryModel.Testing;

public class PortableExpressionTests
{
    private static readonly Column Amount = new("amount");
    private static readonly Parameter Value = new("value");

    [Test]
    public void ArithmeticPreservesStructureAndOrder()
    {
        foreach (var op in Enum.GetValues<ArithmeticOperator>())
        {
            var a = new Arithmetic(Amount, op, Value);
            Assert.That(a, Is.EqualTo(new Arithmetic(new Column("amount"), op, new Parameter("value"))));
            Assert.That(a, Is.Not.EqualTo(new Arithmetic(Value, op, Amount)));
            Assert.That(new Arithmetic(a, op, Value), Is.Not.EqualTo(new Arithmetic(Amount, op, a)));
            var test = new Comparison(a, ComparisonOperator.GreaterThan, Value);
            Assert.That(new Projection(a).Expression, Is.EqualTo(test.Left));
        }
        Assert.Throws<ArgumentNullException>(() => new Arithmetic(null!, ArithmeticOperator.Divide, Value));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Arithmetic(Amount, (ArithmeticOperator)99, Value));
    }

    [Test]
    public void TrimComposesWithLengthAndLiteralTextTests()
    {
        Expression[] args = [Value];
        var trimmed = new Call(Function.Trim, args);
        args[0] = Amount;
        var length = new Call(Function.Length, trimmed);
        Assert.That(length, Is.EqualTo(new Call(Function.Length, new Call(Function.Trim, Value))));
        Assert.Throws<ArgumentException>(() => new Call(Function.Trim, Amount, Value));
        foreach (var op in Enum.GetValues<TextMatchOperator>())
        {
            var search = Literal.From("50%_off!");
            var match = new TextMatch(trimmed, op, search);
            Assert.That(match, Is.EqualTo(new TextMatch(trimmed, op, search)));
            Assert.That(match, Is.Not.EqualTo(new TextMatch(trimmed, op, search, TextComparison.IgnoreCase)));
            Assert.That(new Not(match).Operand, Is.EqualTo(new Projection(match).Expression));
        }
        Assert.Throws<ArgumentException>(() => new TextMatch(Value, TextMatchOperator.Contains, Literal.From(3)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextMatch(Value, (TextMatchOperator)9, Amount));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextMatch(Value, TextMatchOperator.Contains, Amount, (TextComparison)9));
    }

    [Test]
    public void ExtractionValidatesTheInputFamily()
    {
        foreach (var part in Enum.GetValues<DatePart>())
        {
            var component = new Extract(Value, part);
            Assert.That(component, Is.EqualTo(new Extract(new Parameter("value"), part, ScalarType.DateTime)));
            Assert.That(component, Is.Not.EqualTo(new Extract(Value, part, ScalarType.DateTimeOffset)));
            Assert.That(new Comparison(component, ComparisonOperator.Equal, Amount).Left, Is.EqualTo(component));
        }
        Assert.Throws<ArgumentException>(() => new Extract(Value, DatePart.Month, ScalarType.Time));
        Assert.Throws<ArgumentException>(() => new Extract(Value, DatePart.Minute, ScalarType.Date));
        Assert.Throws<ArgumentException>(() => new Extract(Value, DatePart.Hour, ScalarType.Text));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Extract(Value, (DatePart)99));
        Assert.Throws<ArgumentNullException>(() => new Extract(null!, DatePart.Day));
    }

    [Test]
    public void ConversionAndFallbackAreStructural()
    {
        var converted = new ScalarConversion(Value, ScalarType.Text, ScalarType.Decimal);
        var fallback = new Conditional(new NullTest(converted), Literal.From(0m), converted);
        Assert.That(fallback, Is.EqualTo(new Conditional(new NullTest(converted), Literal.From(0m),
            new ScalarConversion(new Parameter("value"), ScalarType.Text, ScalarType.Decimal))));
        Assert.That(converted, Is.Not.EqualTo(new ScalarConversion(Value, ScalarType.Text, ScalarType.Integer)));
        Assert.Throws<ArgumentNullException>(() => new Conditional(null!, Value, Amount));
        Assert.Throws<ArgumentNullException>(() => new ScalarConversion(null!, ScalarType.Text, ScalarType.Date));
        Assert.Throws<ArgumentException>(() => new ScalarConversion(Amount, ScalarType.Boolean, ScalarType.Time));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ScalarConversion(Value, ScalarType.Text, (ScalarType)99));
    }
}
