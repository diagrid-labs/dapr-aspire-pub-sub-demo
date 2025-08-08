using System.Collections.Immutable;
using System.Reflection;
using AppHost;
using Aspire.Hosting.Lifecycle;
using CommunityToolkit.Aspire.Hosting.Dapr;
using Projects;

var executingPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) 
    ?? throw new("Where am I?");

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDapr();

builder.Services.AddLifecycleHook<FlowDaprSidecarAnnotations>();

var mqtt = builder
    .AddContainer("mqtt", "eclipse-mosquitto")
    .WithBindMount(Path.Join(executingPath, "resources", "mosquitto", "config"), "/mosquitto/config")
    .WithVolume("dapr-aspire-demo-mqtt", "/mosquitto/data")
    .WithEndpoint(1883, 1883);

var amqpUsername = builder.AddParameter("amqp-username", "demo");
var amqpPassword = builder.AddParameter("amqp-password", "demo");
var amqp = builder
    .AddRabbitMQ("amqp", amqpUsername, amqpPassword, port: 5672)
    .WithDataVolume("dapr-aspire-demo-amqp")
    .WithManagementPlugin()
;

var eventReceiver = builder
    .AddProject<EventReceiver>("event-receiver")
    // see: https://docs.dapr.io/reference/cli/dapr-run/
    .WithDaprSidecar(new DaprSidecarOptions
    {
        LogLevel = "debug",
        ResourcesPaths = new[] { Path.Join(executingPath, "resources", "dapr") }.ToImmutableSortedSet(),
    })
    .WaitFor(mqtt)
    .WaitFor(amqp)
;

builder.Build().Run();
