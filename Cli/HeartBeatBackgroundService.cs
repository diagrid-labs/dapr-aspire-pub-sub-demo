using Dapr.Client;

namespace Cli;

public class HeartBeatBackgroundService(DaprClient daprClient, Messages messages) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (! stoppingToken.IsCancellationRequested)
        {
            try
            {
                var numberOfMessages = 5;
                var message = "Beat...";
                
                for (var i = 0; i < numberOfMessages; i++)
                    await daprClient.PublishEventAsync("mqtt-pubsub", "demo", message, stoppingToken);
                
                messages.Channel.Writer.TryWrite(new InMessage(message));
            }
            catch (Exception ex)
            {
                messages.Channel.Writer.TryWrite(new InMessage($"Waiting for Dapr..."));
            }

            await Task.Delay(10 * 1000, stoppingToken);
        }
    }
}