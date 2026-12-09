public class TrackStartedEventArgs<T> : EventArgs
{
    public T Track { get; }
    public int Position { get; }

    public TrackStartedEventArgs(T track, int position)
    {
        Track = track;
        Position = position;
    }
}
