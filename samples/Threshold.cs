using System;
using DubUrl.QueryModel;

var field = new Column("amount");
var threshold = new Parameter("threshold");
var test = new IsTrue(new Comparison(field, ComparisonOperator.GreaterThan, threshold));
var query = new SelectQuery(new NamedSource(new ObjectName("sales")),
    [new Projection(test, "matches"), new Projection(new Not(test), "excluded")], test);
var bindings = new[] { (threshold.Name, Value: 100) };
Console.WriteLine($"{query.Source.Identity.Name} filtered by {field.Name} greater than {bindings[0].Value}");
