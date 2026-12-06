using Microsoft.AspNetCore.Components;

namespace Portfolio.UI.Pages;

/// <summary>
/// Pages are rendered twice: once on the server as HTML (so search engines and the first paint see the content),
/// then again when the live connection starts. This hands the data loaded for the first render to the second, so
/// the database is read once and the page doesn't flash back to its loading state.
/// </summary>
public sealed class PrerenderedData : IDisposable
{
    private readonly PersistentComponentState _state;
    private readonly List<PersistingComponentStateSubscription> _subscriptions = [];

    public PrerenderedData(PersistentComponentState state) => _state = state;

    /// <summary>The value saved under <paramref name="key"/> by the server render, or else the result of <paramref name="load"/>.</summary>
    public async Task<T> LoadAsync<T>(string key, Func<Task<T>> load)
    {
        var value = _state.TryTakeFromJson<T>(key, out var saved) ? saved! : await load();

        // Only the server render's callbacks run, writing the value into the page for the live render to pick up.
        _subscriptions.Add(_state.RegisterOnPersisting(() =>
        {
            _state.PersistAsJson(key, value);
            return Task.CompletedTask;
        }));

        return value;
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        _subscriptions.Clear();
    }
}
