using Dapr;
using Dapr.Client;
using Dapr.Messaging.PublishSubscribe.Extensions;
using Microsoft.AspNetCore.Mvc;
using ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddDaprClient();
builder.Services.AddDaprPubSubClient();

var host = builder.Build();

host.UseCloudEvents();
host.MapSubscribeHandler();

host.MapPost(
    "demo",
    [Topic("mqtt-pubsub", "demo")]
    async (
        [FromServices] DaprClient daprClient,
        [FromBody] string message
    ) =>
    {
        // note: We add the word "heart" here, just to modify the message a little.
        await daprClient.PublishEventAsync("amqp-pubsub", "demo", $"Heart {message}");
    });

host.Run();
