public class Playlist<T> where T : IPlayable
{
    private readonly List<T> _tracks = new();
    private Func<int, int, int>? _nextTrackRule;
    private int _currentIndex = -1;

    public event EventHandler<TrackStartedEventArgs<T>>? TrackStarted;

    public int Count => _tracks.Count;
    public int CurrentIndex => _currentIndex;

    public void Add(T track) => _tracks.Add(track);

    public void SetNextTrackRule(Func<int, int, int>? rule) => _nextTrackRule = rule;

    public int GetTotalDuration()
    {
        int total = 0;
        foreach (T track in _tracks)
        {
            total += track.DurationSeconds;
        }
        return total;
    }

    public T? GetCurrentTrack() =>
        _currentIndex >= 0 && _currentIndex < _tracks.Count
            ? _tracks[_currentIndex]
            : default;

    public T? GetTrack(int index) =>
        index >= 0 && index < _tracks.Count ? _tracks[index] : default;

    public void Next()
    {
        if (_tracks.Count == 0)
        {
            Console.WriteLine("Плейлист порожній.");
            return;
        }

        int nextIndex = _nextTrackRule?.Invoke(_currentIndex, _tracks.Count)
            ?? (_currentIndex + 1) % _tracks.Count;

        if (nextIndex < 0 || nextIndex >= _tracks.Count)
        {
            nextIndex = (nextIndex + _tracks.Count) % _tracks.Count;
        }

        _currentIndex = nextIndex;
        OnTrackStarted(new TrackStartedEventArgs<T>(_tracks[_currentIndex], _currentIndex));
    }

    public void ForEach(Action<T> action)
    {
        foreach (T track in _tracks)
        {
            action(track);
        }
    }

    protected virtual void OnTrackStarted(TrackStartedEventArgs<T> e) =>
        TrackStarted?.Invoke(this, e);
}
