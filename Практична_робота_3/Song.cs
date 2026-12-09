public class Song : IPlayable
{
    public string Title { get; }
    public string Artist { get; }
    public int DurationSeconds { get; }

    public Song(string title, string artist, int durationSeconds)
    {
        Title = title;
        Artist = artist;
        DurationSeconds = durationSeconds;
    }

    public override string ToString() => $"{Title} - {Artist} ({DurationSeconds} с)";
}
