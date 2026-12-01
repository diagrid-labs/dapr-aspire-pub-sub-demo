using System.Net.Http.Json;
using Dapr.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace EventReceiver.Tests;

// Pins what the mqtt-pubsub "demo" handler in EventReceiver/Program.cs does today,
// with DaprClient substituted so no sidecar is needed.
public class DemoHandlerTests : IDisposable
{
    // Program is internal (top-level statements), so the factory stays private to this class.
    private sealed class ReceiverFactory : WebApplicationFactory<Program>
    {
        public DaprClient DaprClient { get; } = Substitute.For<DaprClient>();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.AddSingleton(DaprClient);
            });
        }
    }

    private readonly ReceiverFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Heartbeat_message_is_republished_to_amqp_as_heart_beat()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/demo", "Beat...", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        await _factory.DaprClient.Received(1).PublishEventAsync("amqp-pubsub", "demo", "Heart Beat...", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("Dapr is awesome!", "Received: Dapr is awesome!")]
    [InlineData("hello", "Received: hello")]
    [InlineData("beat...", "Received: beat...")]
    public async Task Other_messages_are_republished_to_amqp_with_received_prefix(string message, string expected)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/demo", message, TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        await _factory.DaprClient.Received(1).PublishEventAsync("amqp-pubsub", "demo", expected, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Subscribe_endpoint_lists_the_mqtt_demo_topic_routed_to_demo()
    {
        var subscriptions = await _factory.CreateClient()
            .GetFromJsonAsync<List<Subscription>>("/dapr/subscribe", TestContext.Current.CancellationToken);

        var subscription = Assert.Single(subscriptions!);
        Assert.Equal("mqtt-pubsub", subscription.PubsubName);
        Assert.Equal("demo", subscription.Topic);
        Assert.Equal("demo", subscription.Route.TrimStart('/'));
    }

    private record Subscription(string PubsubName, string Topic, string Route);
}
