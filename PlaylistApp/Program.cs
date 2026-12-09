class Program
{
    private static readonly Dictionary<string, Func<int, int, int>> NextTrackModes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["repeat"] = (current, count) => current < 0 ? 0 : current,
            ["random"] = (current, count) => Random.Shared.Next(count),
            ["reverse"] = (current, count) =>
                current < 0 ? count - 1 : (current - 1 + count) % count
        };

    static void Main()
    {
        var playlist = new Playlist<Song>();
        var history = new List<Song>();
        var listenCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        string modeName = "по порядку";

        playlist.Add(new Song("Мрія", "Океан Ельзи", 245));
        playlist.Add(new Song("Птахи", "Жадан і Собаки", 198));
        playlist.Add(new Song("Осінь", "The Unsleeping", 220));

        playlist.TrackStarted += LogTrackStarted;
        EventHandler<TrackStartedEventArgs<Song>> historyHandler =
            (sender, e) =>
            {
                history.Add(e.Track);
                listenCounts.TryGetValue(e.Track.Title, out int count);
                listenCounts[e.Track.Title] = count + 1;
            };
        playlist.TrackStarted += historyHandler;

        bool isRunning = true;
        while (isRunning)
        {
            Console.WriteLine("\n=== Музичний плейлист ===");
            Console.WriteLine("0. Вихід");
            Console.WriteLine("1. Додати трек");
            Console.WriteLine("2. Показати плейлист");
            Console.WriteLine("3. Наступний трек");
            Console.WriteLine("4. Обрати режим");
            Console.WriteLine("5. Показати історію");

            int choice = ReadInt("Ваш вибір: ", 0, 5);
            isRunning = choice switch
            {
                1 => HandleAdd(playlist),
                2 => HandleShow(playlist, modeName),
                3 => HandleNext(playlist),
                4 => HandleMode(playlist, ref modeName),
                5 => HandleHistory(history, listenCounts),
                0 => false,
                _ => true
            };
        }

        Console.WriteLine($"Роботу завершено. Прослуховування за сеанс: {history.Count}.");
    }

    static void LogTrackStarted(object? sender, TrackStartedEventArgs<Song> e)
    {
        Console.WriteLine($"Зараз грає: {e.Track.Title} — позиція {e.Position + 1}");
    }

    static bool HandleAdd(Playlist<Song> playlist)
    {
        string title = ReadNonEmpty("Назва треку: ");
        string artist = ReadNonEmpty("Виконавець: ");
        int duration = ReadInt("Тривалість у секундах: ", 1, int.MaxValue);
        playlist.Add(new Song(title, artist, duration));
        Console.WriteLine("Трек додано.");
        return true;
    }

    static bool HandleShow(Playlist<Song> playlist, string modeName)
    {
        if (playlist.Count == 0)
        {
            Console.WriteLine("Плейлист порожній.");
            return true;
        }

        Console.WriteLine($"Режим: {modeName}");
        Console.WriteLine($"Загальна тривалість: {FormatDuration(playlist.GetTotalDuration())}");

        playlist.ForEach(track =>
        {
            int index = FindTrackIndex(playlist, track);
            string mark = index == playlist.CurrentIndex ? " [поточний]" : "";
            Console.WriteLine($"- {index + 1}. {track}{mark}");
        });
        return true;
    }

    static bool HandleNext(Playlist<Song> playlist)
    {
        playlist.Next();
        return true;
    }

    static bool HandleMode(Playlist<Song> playlist, ref string modeName)
    {
        Console.WriteLine("0 - по порядку");
        Console.WriteLine("1 - повтор треку");
        Console.WriteLine("2 - випадковий");
        Console.WriteLine("3 - зворотний");

        int choice = ReadInt("Режим: ", 0, 3);
        Func<int, int, int>? rule = choice switch
        {
            1 => NextTrackModes["repeat"],
            2 => NextTrackModes["random"],
            3 => NextTrackModes["reverse"],
            _ => null
        };

        modeName = choice switch
        {
            1 => "повтор треку",
            2 => "випадковий",
            3 => "зворотний",
            _ => "по порядку"
        };

        playlist.SetNextTrackRule(rule);
        Console.WriteLine($"Режим змінено: {modeName}");
        return true;
    }

    static bool HandleHistory(
        List<Song> history,
        Dictionary<string, int> listenCounts)
    {
        if (history.Count == 0)
        {
            Console.WriteLine("Історія прослуховування порожня.");
            return true;
        }

        Console.WriteLine("Історія прослуховування:");
        for (int i = 0; i < history.Count; i++)
        {
            Console.WriteLine($"- {i + 1}. {history[i].Title}");
        }

        Console.WriteLine("Кількість прослуховувань:");
        listenCounts.ToList().ForEach(pair =>
            Console.WriteLine($"- {pair.Key}: {pair.Value}"));
        return true;
    }

    static int FindTrackIndex(Playlist<Song> playlist, Song target)
    {
        for (int i = 0; i < playlist.Count; i++)
        {
            if (ReferenceEquals(playlist.GetTrack(i), target))
            {
                return i;
            }
        }
        return -1;
    }

    static string FormatDuration(int seconds)
    {
        int hours = seconds / 3600;
        int minutes = seconds % 3600 / 60;
        int remainingSeconds = seconds % 60;
        return hours > 0
            ? $"{hours} год {minutes:D2} хв {remainingSeconds:D2} с"
            : $"{minutes} хв {remainingSeconds:D2} с";
    }

    static string ReadNonEmpty(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }
            Console.WriteLine("Значення не може бути порожнім.");
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();
            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }
            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}
