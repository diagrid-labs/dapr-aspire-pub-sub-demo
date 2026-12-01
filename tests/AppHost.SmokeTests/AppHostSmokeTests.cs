using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AppHost.SmokeTests;

// Starts the whole AppHost (Mosquitto, RabbitMQ, EventReceiver and its Dapr sidecar) and
// needs Docker and an initialized Dapr (dapr init --runtime-version 1.19.2). It uses the
// fixed ports 1883 and 5672, so stop `aspire run` / `dotnet run --project AppHost` first.
public class AppHostSmokeTests
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task EventReceiver_receives_the_demo_message_published_by_message_sender()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        // The testing builder randomizes ports by default. The Dapr components in
        // AppHost/resources/dapr point at localhost:1883 and localhost:5672, so keep the fixed ports.
        var appHost = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>(
            ["DcpPublisher:RandomizePorts=false"],
            cancellationToken);
        await using var app = await appHost.BuildAsync(cancellationToken);
        await app.StartAsync(cancellationToken);

        using (var startup = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            startup.CancelAfter(StartupTimeout);
            foreach (var resource in new[] { "mqtt", "amqp", "event-receiver", "event-receiver-dapr-cli" })
                await app.ResourceNotifications.WaitForResourceHealthyAsync(resource, startup.Token);
        }

        // EventReceiver logs one "Request finished ... POST .../demo ... 200" line per message
        // it handled. It answers 200 after it re-published the message to amqp-pubsub.
        var received = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var seen = new System.Collections.Concurrent.ConcurrentQueue<string>();
        using var watch = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var watcher = Task.Run(async () =>
        {
            var logs = app.Services.GetRequiredService<ResourceLoggerService>();
            var eventReceiver = app.Services.GetRequiredService<DistributedApplicationModel>()
                .Resources.Single(r => r.Name == "event-receiver");
            try
            {
                await foreach (var batch in logs.WatchAsync(eventReceiver).WithCancellation(watch.Token))
                {
                    foreach (var line in batch)
                    {
                        seen.Enqueue(line.Content);
                        if (line.Content.Contains("POST") && line.Content.Contains("/demo") && line.Content.Contains(" 200 "))
                            received.TrySetResult();
                    }
                }
            }
            catch (OperationCanceledException) when (watch.IsCancellationRequested)
            {
            }
        }, CancellationToken.None);

        // message-sender runs `dapr publish --topic demo --pubsub mqtt-pubsub`, the same thing
        // its "Publish message" button in the dashboard does. The Dapr sidecar may not have
        // subscribed to the MQTT topic yet (messages sent before that are lost), so send again
        // every few seconds until EventReceiver has handled one.
        var commands = app.Services.GetRequiredService<ResourceCommandService>();
        var deadline = DateTime.UtcNow + ReceiveTimeout;
        while (!received.Task.IsCompleted && DateTime.UtcNow < deadline)
        {
            await commands.ExecuteCommandAsync("message-sender", KnownResourceCommands.StartCommand, cancellationToken);
            await Task.WhenAny(received.Task, Task.Delay(TimeSpan.FromSeconds(5), cancellationToken));
        }

        watch.Cancel();
        await watcher.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);

        Assert.True(received.Task.IsCompletedSuccessfully,
            $"EventReceiver did not log a handled POST /demo within {ReceiveTimeout.TotalSeconds:0} seconds. Last EventReceiver log lines: " + string.Join(" | ", seen.TakeLast(10)));
    }
}
