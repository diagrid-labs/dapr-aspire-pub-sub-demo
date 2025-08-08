using System.Threading.Channels;

namespace Cli;

public class Messages
{
    public readonly Channel<Message> Channel = System.Threading.Channels.Channel.CreateUnbounded<Message>();
}

public interface Message;

public record InMessage(string Text) : Message;
public record OutMessage(string Text) : Message;
