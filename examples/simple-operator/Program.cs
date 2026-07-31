using k8s.Operator;
using simple_operator;
using simple_operator.Domain;
using simple_operator.Features;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOperator(x =>
{
    x.Name = "simple-operator";
    x.Namespace = "default";

    x.JsonSerializerContext = AppJsonSerializerContext.Default;

    x.Install.Resources.Add(typeof(V1TodoItem));
    x.Install.Resources.Add(typeof(V1MyApp));
});

var app = builder.Build();

app.AddReconciler<V1TodoItem>(V1TodoItemReconciler.ReconcileAsync);
app.AddReconciler<V1MyApp>(V1MyAppReconciler.ReconcileAsync);

await app.RunOperatorAsync();
