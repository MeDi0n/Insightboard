using System.Threading.Channels;

namespace Insightboard.Api.Background;

public class DashboardGenerationQueue
{
    private readonly Channel<DashboardJob> _channel = Channel.CreateUnbounded<DashboardJob>();

    public ValueTask EnqueueAsync(DashboardJob job)
    {
        return _channel.Writer.WriteAsync(job);
    }

    public ValueTask<DashboardJob> DequeueAsync(CancellationToken cancellationToken)
    {
        return _channel.Reader.ReadAsync(cancellationToken);
    }
}
