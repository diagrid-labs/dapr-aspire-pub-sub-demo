using Spectre.Console;

namespace Cli;

public class UiBackgroundService(Messages messages) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var layout = new Layout("root")
            .SplitRows([
                new Layout("top").SplitColumns([
                    new Layout("left"),
                    new Layout("right"),
                ]),
                new Layout("bottom"),
            ]);

        var interactive = new Panel("Ctrl-C to exit...")
            .Expand();
        
        layout["bottom"]
            .Size(3)
            .Update(interactive);
        
        await AnsiConsole.Live(layout).StartAsync(async (context) =>
        {
            object? next = null;
            var inBuffer = new StringWriter();
            var outBuffer = new StringWriter();
            
            while (! stoppingToken.IsCancellationRequested)
            {
                switch (next)
                {
                    case InMessage message: await inBuffer.WriteLineAsync(message.Text); break;
                    case OutMessage message: await outBuffer.WriteLineAsync(message.Text); break;
                }

                var messagesIn = new Panel(inBuffer.ToString())
                    .Expand();
            
                var messagesOut = new Panel(outBuffer.ToString())
                    .Expand();
                
                layout["left"].Update(messagesIn);
                layout["right"].Update(messagesOut);
                
                context.Refresh();

                await messages.Channel.Reader.WaitToReadAsync(stoppingToken);
                next = await messages.Channel.Reader.ReadAsync(stoppingToken);
            }
        });
    }
}