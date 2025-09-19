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

host.MapPost("demo", async (
    [FromServices] DaprClient daprClient,
    [FromBody] string message
) =>
{
    var response = message switch
    {
        // note: We add the word "heart" here, just to modify the default message a little.
        "Beat..." => $"Heart {message}",
        _ => $"Received: {message}",
    };

    await daprClient.PublishEventAsync("amqp-pubsub", "demo", response);

    return TypedResults.Ok();
})
.WithTopic("mqtt-pubsub", "demo");

host.Run();
