using Ledger.Core;

namespace Ledger.Infrastructure;

public sealed class EventBus
{
    private readonly List<Action<ILedgerEvent>> _subscribers = new();
    private readonly object _lock = new();

    public IDisposable Subscribe(Action<ILedgerEvent> handler)
    {
        lock (_lock)
        {
            _subscribers.Add(handler);
        }

        return new Subscription(() => Unsubscribe(handler));
    }

    public void Publish(ILedgerEvent ledgerEvent)
    {
        List<Action<ILedgerEvent>> handlers;
        lock (_lock)
        {
            handlers = _subscribers.ToList();
        }

        foreach (var handler in handlers)
        {
            handler(ledgerEvent);
        }
    }

    private void Unsubscribe(Action<ILedgerEvent> handler)
    {
        lock (_lock)
        {
            _subscribers.Remove(handler);
        }
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Action _dispose;
        private bool _isDisposed;

        public Subscription(Action dispose)
        {
            _dispose = dispose;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _dispose();
            _isDisposed = true;
        }
    }
}
