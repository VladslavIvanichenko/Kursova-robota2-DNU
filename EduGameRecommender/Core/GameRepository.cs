using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EduGames.Core;

/// <summary>Завантаження та перевірка бази фактів (ігор) із JSON.</summary>
public static class GameRepository
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static List<Game> LoadFromJson(string json)
    {
        var games = JsonSerializer.Deserialize<List<Game>>(json, Options)
                    ?? throw new InvalidDataException("Файл бази ігор порожній.");
        Validate(games);
        return games;
    }

    public static List<Game> LoadFromFile(string path) => LoadFromJson(File.ReadAllText(path));

    public static List<Game> LoadEmbedded()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("games.json")
                           ?? throw new InvalidDataException("Вбудовану базу ігор не знайдено.");
        using var reader = new StreamReader(stream);
        return LoadFromJson(reader.ReadToEnd());
    }

    /// <summary>Перевірка узгодженості бази: кожне правило має працювати з коректними атрибутами.</summary>
    public static void Validate(IReadOnlyCollection<Game> games)
    {
        var names = new HashSet<string>();
        foreach (var g in games)
        {
            if (string.IsNullOrWhiteSpace(g.Name)) throw new InvalidDataException("Гра без назви.");
            if (!names.Add(g.Name)) throw new InvalidDataException($"Дубль назви: {g.Name}.");
            if (g.Platforms.Count == 0) throw new InvalidDataException($"{g.Name}: не вказано платформ.");
            if (g.MinAge < 0 || g.MinAge > g.MaxAge) throw new InvalidDataException($"{g.Name}: некоректний віковий діапазон.");
            if (g.SessionMinutes <= 0) throw new InvalidDataException($"{g.Name}: тривалість сесії має бути додатною.");
            if (g.Rating is < 1 or > 10) throw new InvalidDataException($"{g.Name}: рейтинг поза межами 1-10.");
            foreach (var (skill, level) in g.Skills)
                if (level is < 0 or > 5) throw new InvalidDataException($"{g.Name}: рівень навички {skill} поза межами 0-5.");
        }
    }
}
