using Cli;
using Dapr.Client;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Cli.Tests;

// Pins what the CLI publishes to the mqtt-pubsub "demo" topic today.
public class HeartBeatTests
{
    [Fact]
    public async Task Publishes_five_beat_messages_to_mqtt_pubsub_and_reports_one_in_message()
    {
        var daprClient = Substitute.For<DaprClient>();
        var messages = new Messages();
        using var service = new HeartBeatBackgroundService(daprClient, messages);

        await service.StartAsync(TestContext.Current.CancellationToken);
        var next = await messages.Channel.Reader.ReadAsync(TestContext.Current.CancellationToken);
        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new InMessage("Beat..."), next);
        await daprClient.Received(5).PublishEventAsync("mqtt-pubsub", "demo", "Beat...", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reports_waiting_for_dapr_when_publishing_fails()
    {
        var daprClient = Substitute.For<DaprClient>();
        daprClient
            .PublishEventAsync("mqtt-pubsub", "demo", "Beat...", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("sidecar not ready"));
        var messages = new Messages();
        using var service = new HeartBeatBackgroundService(daprClient, messages);

        await service.StartAsync(TestContext.Current.CancellationToken);
        var next = await messages.Channel.Reader.ReadAsync(TestContext.Current.CancellationToken);
        await service.StopAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new InMessage("Waiting for Dapr..."), next);
    }
}
