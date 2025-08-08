using System.Reflection;
using Cli;
using Dapr;
using Dapr.Messaging.PublishSubscribe.Extensions;
using Microsoft.AspNetCore.Mvc;

var hostBuilder = WebApplication.CreateBuilder(args);

var executingPath = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) 
     ?? throw new("Where am I?");

hostBuilder.Logging.ClearProviders();

var serviceCollection = hostBuilder.Services;

serviceCollection.AddDaprSidekick((daprSidekickOptions) =>
{
    daprSidekickOptions.Sidecar = new()
    {
        ComponentsDirectory = Path.Join(executingPath, "resources", "dapr"),
        ResourcesDirectory = Path.Join(executingPath, "resources", "dapr"),
    };
});
    
serviceCollection.AddDaprClient();
serviceCollection.AddDaprPubSubClient();

serviceCollection.AddSingleton<Messages>();

serviceCollection.AddHostedService<UiBackgroundService>();
serviceCollection.AddHostedService<HeartBeatBackgroundService>();

var host = hostBuilder.Build();

host.UseCloudEvents();
host.MapSubscribeHandler();

host.MapPost(
    "demo",
    [Topic("amqp-pubsub", "demo")]
    async (
        [FromServices] Messages messages,
        [FromBody] string message
    ) =>
    {
        messages.Channel.Writer.TryWrite(new OutMessage(message));
    });

await host.RunAsync();
