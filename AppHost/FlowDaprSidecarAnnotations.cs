using Aspire.Hosting.Eventing;
using Aspire.Hosting.Lifecycle;

namespace AppHost;

// note: This is a small fix to ensure the dapr container comes up at the right time.
// see: https://gist.github.com/davidfowl/86a7c0fd3e419f5714d0c03c8c1bca3c
class FlowDaprSidecarAnnotations : IDistributedApplicationEventingSubscriber
{
    public Task SubscribeAsync(
        IDistributedApplicationEventing eventing,
        DistributedApplicationExecutionContext executionContext,
        CancellationToken cancellationToken)
    {
        eventing.Subscribe<BeforeStartEvent>((@event, _) =>
        {
            var resourceMap = @event.Model.Resources.ToDictionary(r => r.Name, r => r);
            var amqpResource = resourceMap["amqp"];

            resourceMap["event-receiver-dapr-cli"].Annotations.Add(new WaitAnnotation(amqpResource, WaitType.WaitUntilHealthy));

            return Task.CompletedTask;
        });

        return Task.CompletedTask;
    }
}
