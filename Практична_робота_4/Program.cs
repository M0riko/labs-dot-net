using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

public record Student(string Name, string Group);
public record Grade(string StudentName, string Subject, int Score);

class Program
{
    static readonly List<Student> Students = new()
    {
        new("Андрейченко Марія", "КН-21"),
        new("Бондаренко Олег", "КН-21"),
        new("Василенко Софія", "КН-21"),
        new("Гнатюк Дмитро", "КН-22"),
        new("Коваленко Ірина", "КН-22"),
        new("Лисенко Артем", "КН-22"),
        new("Мельник Дарина", "КН-23"),
        new("Павленко Максим", "КН-23"),
        new("Романенко Анна", "КН-23")
    };

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    static List<Grade> _grades = new();

    static async Task Main()
    {
        bool isRunning = true;
        while (isRunning)
        {
            Console.WriteLine("\n=== Зведена відомість успішності ===");
            Console.WriteLine("0. Вихід");
            Console.WriteLine("1. Завантажити оцінки одночасно");
            Console.WriteLine("2. Завантажити оцінки послідовно");
            Console.WriteLine("3. Рейтинг студентів");
            Console.WriteLine("4. Середній бал за предметами в групах");
            Console.WriteLine("5. Боржники");
            Console.WriteLine("6. Студенти групи за порогом");
            Console.WriteLine("7. Зберегти рейтинг у JSON");

            int choice = ReadInt("Ваш вибір: ", 0, 7);
            isRunning = choice switch
            {
                1 => await LoadAsync(parallel: true),
                2 => await LoadAsync(parallel: false),
                3 => ShowRanking(),
                4 => ShowGroupSubjectAverages(),
                5 => ShowDebtors(),
                6 => ShowStudentsByThreshold(),
                7 => await SaveRankingAsync(),
                0 => false,
                _ => true
            };
        }
    }

    static async Task<bool> LoadAsync(bool parallel)
    {
        Console.WriteLine("Завантаження оцінок...");
        var stopwatch = Stopwatch.StartNew();
        List<Grade>[] parts;

        if (parallel)
        {
            parts = await Task.WhenAll(
                LoadMathAsync(),
                LoadProgrammingAsync(),
                LoadEnglishAsync());
        }
        else
        {
            parts =
            [
                await LoadMathAsync(),
                await LoadProgrammingAsync(),
                await LoadEnglishAsync()
            ];
        }

        stopwatch.Stop();
        _grades = parts.SelectMany(part => part).ToList();
        Console.WriteLine(
            $"Завантажено {_grades.Count} оцінок за {stopwatch.ElapsedMilliseconds} мс " +
            $"({(parallel ? "одночасно" : "послідовно")}).");
        return true;
    }

    static async Task<List<Grade>> LoadMathAsync()
    {
        await Task.Delay(1800);
        return new List<Grade>
        {
            new("Андрейченко Марія", "Вища математика", 92),
            new("Бондаренко Олег", "Вища математика", 67),
            new("Василенко Софія", "Вища математика", 88),
            new("Гнатюк Дмитро", "Вища математика", 75),
            new("Коваленко Ірина", "Вища математика", 58),
            new("Лисенко Артем", "Вища математика", 81),
            new("Мельник Дарина", "Вища математика", 94),
            new("Павленко Максим", "Вища математика", 55)
        };
    }

    static async Task<List<Grade>> LoadProgrammingAsync()
    {
        await Task.Delay(1200);
        return new List<Grade>
        {
            new("Андрейченко Марія", "Програмування", 96),
            new("Бондаренко Олег", "Програмування", 72),
            new("Василенко Софія", "Програмування", 91),
            new("Гнатюк Дмитро", "Програмування", 84),
            new("Коваленко Ірина", "Програмування", 63),
            new("Лисенко Артем", "Програмування", 52),
            new("Мельник Дарина", "Програмування", 89)
        };
    }

    static async Task<List<Grade>> LoadEnglishAsync()
    {
        await Task.Delay(700);
        return new List<Grade>
        {
            new("Андрейченко Марія", "Англійська мова", 85),
            new("Бондаренко Олег", "Англійська мова", 58),
            new("Василенко Софія", "Англійська мова", 93),
            new("Гнатюк Дмитро", "Англійська мова", 79),
            new("Коваленко Ірина", "Англійська мова", 54),
            new("Лисенко Артем", "Англійська мова", 86),
            new("Мельник Дарина", "Англійська мова", 90),
            new("Павленко Максим", "Англійська мова", 65)
        };
    }

    static bool ShowRanking()
    {
        if (!HasData())
        {
            return true;
        }

        var ranking = Students
            .Select(student =>
            {
                var studentGrades = _grades
                    .Where(grade => grade.StudentName == student.Name)
                    .Select(grade => grade.Score)
                    .ToList();

                return new
                {
                    student.Name,
                    student.Group,
                    Average = studentGrades.Count == 0 ? (double?)null : studentGrades.Average(),
                    SubjectsCount = studentGrades.Count
                };
            })
            .OrderByDescending(item => item.Average ?? -1)
            .ThenBy(item => item.Name)
            .ToList();

        foreach (var item in ranking)
        {
            Console.WriteLine(item.Average is null
                ? $"{item.Name} ({item.Group}) — немає оцінок"
                : $"{item.Name} ({item.Group}) — {item.Average:F2} балів ({item.SubjectsCount} предмети)");
        }
        return true;
    }

    static bool ShowGroupSubjectAverages()
    {
        if (!HasData())
        {
            return true;
        }

        var averages =
            from grade in _grades
            join student in Students
                on grade.StudentName equals student.Name
            group grade by new { student.Group, grade.Subject } into groupItem
            orderby groupItem.Key.Group, groupItem.Key.Subject
            select new
            {
                groupItem.Key.Group,
                groupItem.Key.Subject,
                Average = groupItem.Average(item => item.Score),
                Count = groupItem.Count()
            };

        foreach (var item in averages)
        {
            Console.WriteLine($"{item.Group}, {item.Subject}: {item.Average:F2} ({item.Count} оцінок)");
        }
        return true;
    }

    static bool ShowDebtors()
    {
        if (!HasData())
        {
            return true;
        }

        var debtors = Students
            .Select(student => new
            {
                student.Name,
                student.Group,
                LowGrades = _grades
                    .Where(grade =>
                        grade.StudentName == student.Name && grade.Score < 60)
                    .ToList()
            })
            .Where(item => item.LowGrades.Any())
            .OrderBy(item => item.Name)
            .ToList();

        if (debtors.Count == 0)
        {
            Console.WriteLine("Боржників не знайдено.");
            return true;
        }

        foreach (var debtor in debtors)
        {
            string subjects = string.Join(", ",
                debtor.LowGrades.Select(grade => $"{grade.Subject} ({grade.Score})"));
            Console.WriteLine($"{debtor.Name} ({debtor.Group}) — {subjects}");
        }
        return true;
    }

    static bool ShowStudentsByThreshold()
    {
        if (!HasData())
        {
            return true;
        }

        string group = ReadNonEmpty("Назва групи: ");
        int threshold = ReadInt("Пороговий середній бал: ", 0, 100);

        bool groupExists = Students.Any(student =>
            string.Equals(student.Group, group, StringComparison.OrdinalIgnoreCase));

        if (!groupExists)
        {
            Console.WriteLine("Групу не знайдено.");
            return true;
        }

        var found = Students
            .Where(student =>
                string.Equals(student.Group, group, StringComparison.OrdinalIgnoreCase))
            .Select(student => new
            {
                student.Name,
                Scores = _grades
                    .Where(grade => grade.StudentName == student.Name)
                    .Select(grade => grade.Score)
                    .ToList()
            })
            .Where(item => item.Scores.Count > 0)
            .Select(item => new
            {
                item.Name,
                Average = item.Scores.Average()
            })
            .Where(item => item.Average >= threshold)
            .OrderByDescending(item => item.Average)
            .ThenBy(item => item.Name)
            .ToList();

        if (found.Count == 0)
        {
            Console.WriteLine("Студентів, які відповідають порогу, не знайдено.");
            return true;
        }

        foreach (var item in found)
        {
            Console.WriteLine($"{item.Name} — {item.Average:F2}");
        }
        return true;
    }

    static async Task<bool> SaveRankingAsync()
    {
        if (!HasData())
        {
            return true;
        }

        var report = Students
            .Select(student =>
            {
                var scores = _grades
                    .Where(grade => grade.StudentName == student.Name)
                    .Select(grade => grade.Score)
                    .ToList();

                return new
                {
                    student.Name,
                    student.Group,
                    Average = scores.Count == 0 ? (double?)null : scores.Average(),
                    Status = scores.Count == 0
                        ? "немає оцінок"
                        : scores.Average() >= 75 ? "успішно" : "потребує уваги"
                };
            })
            .OrderByDescending(item => item.Average ?? -1)
            .ThenBy(item => item.Name)
            .ToList();

        string json = JsonSerializer.Serialize(report, JsonOptions);
        try
        {
            await File.WriteAllTextAsync("gradebook-rating.json", json);
            Console.WriteLine("Рейтинг збережено у gradebook-rating.json");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Не вдалося зберегти звіт: {ex.Message}");
        }
        return true;
    }

    static bool HasData()
    {
        if (_grades.Count > 0)
        {
            return true;
        }

        Console.WriteLine("Немає даних. Спочатку завантажте оцінки пунктом 1 або 2.");
        return false;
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
