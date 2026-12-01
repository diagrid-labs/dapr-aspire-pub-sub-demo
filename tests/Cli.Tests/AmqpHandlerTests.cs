using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Cli.Tests;

// Pins the amqp-pubsub "demo" handler in Cli/Program.cs: it queues an OutMessage for the UI.
// The hosted services (Dapr Sidekick, the Spectre.Console UI and the heartbeat) are removed
// so the test host needs no sidecar and does not take over the terminal.
public class AmqpHandlerTests : IDisposable
{
    // Program is internal (top-level statements), so the factory stays private to this class.
    private sealed class CliFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                foreach (var descriptor in services.Where(d => d.ServiceType == typeof(IHostedService)).ToList())
                    services.Remove(descriptor);
            });
        }
    }

    private readonly CliFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Posted_message_is_queued_as_an_out_message()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/demo", "Heart Beat...", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var messages = _factory.Services.GetRequiredService<Messages>();
        Assert.True(messages.Channel.Reader.TryRead(out var next));
        Assert.Equal(new OutMessage("Heart Beat..."), next);
    }

    [Fact]
    public async Task Subscribe_endpoint_lists_the_amqp_demo_topic()
    {
        var subscriptions = await _factory.CreateClient()
            .GetFromJsonAsync<List<Subscription>>("/dapr/subscribe", TestContext.Current.CancellationToken);

        var subscription = Assert.Single(subscriptions!);
        Assert.Equal("amqp-pubsub", subscription.PubsubName);
        Assert.Equal("demo", subscription.Topic);
        Assert.Equal("demo", subscription.Route.TrimStart('/'));
    }

    private record Subscription(string PubsubName, string Topic, string Route);
}
