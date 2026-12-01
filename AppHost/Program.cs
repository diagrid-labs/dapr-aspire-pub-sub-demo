using System.Reflection;
using AppHost;
using Aspire.Hosting.Lifecycle;
using CommunityToolkit.Aspire.Hosting.Dapr;
using Microsoft.Extensions.DependencyInjection;
using Projects;

var executingPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
    ?? throw new("Where am I?");

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDapr();

builder.Services.AddEventingSubscriber<FlowDaprSidecarAnnotations>();

var mqtt = builder
    .AddContainer("mqtt", "eclipse-mosquitto", "2.0.23")
    .WithBindMount(Path.Join("resources", "mosquitto", "config"), "/mosquitto/config")
    // note: Uncomment to persist between restarts.
    // .WithVolume("dapr-aspire-demo-mqtt", "/mosquitto/data")
    .WithEndpoint(1883, 1883)
;

var amqpUsername = builder.AddParameter("amqp-username", "demo");
var amqpPassword = builder.AddParameter("amqp-password", "demo");
var amqp = builder
    .AddRabbitMQ("amqp", amqpUsername, amqpPassword, port: 5672)
    .WithImageTag("4.1.8")
    .WithBindMount(Path.Join("resources", "rabbitmq", "definitions.json"), "/opt/definitions.json")
    .WithBindMount(Path.Join("resources", "rabbitmq", "rabbitmq.config"), "/etc/rabbitmq/rabbitmq.config")
    // note: Uncomment to persist between restarts.
    // .WithDataVolume("dapr-aspire-demo-amqp")
    .WithManagementPlugin()
;

var eventReceiver = builder
    .AddProject<EventReceiver>("event-receiver")
    // see: https://docs.dapr.io/reference/cli/dapr-run/
    .WithDaprSidecar(new DaprSidecarOptions
    {
        LogLevel = "debug",
        ResourcesPaths = [ Path.Join(executingPath, "resources", "dapr") ],
    })
    .WaitFor(mqtt)
    .WaitFor(amqp)
;

var data = "Dapr is awesome!";

var messageSender = builder
    .AddExecutable("message-sender", "dapr", builder.AppHostDirectory)
    .WithExplicitStart()
    .WithArgs((context) =>
    {
        context.Args.Add("publish");
        context.Args.Add("--publish-app-id");
        context.Args.Add("event-receiver");
        context.Args.Add("--topic");
        context.Args.Add("demo");
        context.Args.Add("--pubsub");
        context.Args.Add("mqtt-pubsub");
        context.Args.Add("--data");
        context.Args.Add(data);
    })
    .WithCommand(
        "send-message", 
        "Publish message", 
        async (context) =>
        {
            #pragma warning disable ASPIREINTERACTION001
            var interactionService = context.Services.GetRequiredService<IInteractionService>();
            var resourceCommandService = context.Services.GetRequiredService<ResourceCommandService>();
            
            var result = await interactionService.PromptInputsAsync("Publish Message",
                "Enter a message to send",
                [
                    new()
                    {
                        Name = "message",
                        Label = "Message",
                        InputType = InputType.Text,
                        Value = data,
                    },
                ],
                cancellationToken: context.CancellationToken
            );

            if (result.Canceled) return CommandResults.Success();

            data = result.Data[0].Value;
            
            return await resourceCommandService.ExecuteCommandAsync(context.ResourceName, "resource-start");
        },
        new()
        {
            IconName = "Send",
            IconVariant = IconVariant.Regular,
            IsHighlighted = true,
        }
    )
;

// note: message-sender only runs when someone clicks "Publish message", so it stays NotStarted.
// CI (DEMO_CI=true, set by the shared smoke workflow) waits for every visible resource to be
// running, so hide it there. It stays startable through its command.
if (Environment.GetEnvironmentVariable("DEMO_CI") == "true")
{
    messageSender.WithInitialState(new()
    {
        ResourceType = "Executable",
        Properties = [],
        IsHidden = true,
    });
}

builder.Build().Run();
