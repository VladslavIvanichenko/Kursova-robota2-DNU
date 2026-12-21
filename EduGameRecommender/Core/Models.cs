namespace EduGames.Core;

/// <summary>Навички, які може розвивати гра (шкала 0-5).</summary>
public enum Skill { Logic, Memory, Attention, Math, Language, Spatial, Creativity, Planning, Knowledge }

public enum Platform { PC, PlayStation, Xbox, Switch, Mobile, Web }

/// <summary>Режим гри в базі фактів.</summary>
public enum GameMode { Single, Multi, Both }

/// <summary>Побажання користувача щодо режиму гри.</summary>
public enum ModePreference { Any, Single, Multi }

public static class Labels
{
    public static string Ua(this Skill s) => s switch
    {
        Skill.Logic => "Логіка",
        Skill.Memory => "Пам’ять",
        Skill.Attention => "Увага",
        Skill.Math => "Математика",
        Skill.Language => "Мови",
        Skill.Spatial => "Просторове мислення",
        Skill.Creativity => "Креативність",
        Skill.Planning => "Планування",
        Skill.Knowledge => "Ерудиція",
        _ => s.ToString()
    };

    public static string Ua(this GameMode m) => m switch
    {
        GameMode.Single => "Одиночний",
        GameMode.Multi => "Мультиплеєр",
        _ => "Обидва"
    };
}

/// <summary>Запис бази фактів: одна розвивальна гра.</summary>
public sealed class Game
{
    public string Name { get; set; } = "";
    public string Genre { get; set; } = "";
    public List<Platform> Platforms { get; set; } = new();
    public int MinAge { get; set; }
    public int MaxAge { get; set; } = 99;
    /// <summary>Типова тривалість однієї ігрової сесії, хв.</summary>
    public int SessionMinutes { get; set; }
    public GameMode Mode { get; set; }
    public bool HasFreeVersion { get; set; }
    /// <summary>Експертна оцінка, 1.0 - 10.0.</summary>
    public double Rating { get; set; }
    public string Description { get; set; } = "";
    /// <summary>Рівень розвитку навичок, 0-5. Відсутня навичка = 0.</summary>
    public Dictionary<Skill, int> Skills { get; set; } = new();

    public int SkillLevel(Skill s) => Skills.TryGetValue(s, out var v) ? v : 0;
}

/// <summary>Динамічні факти про поточного користувача (профіль).</summary>
public sealed class UserProfile
{
    public int Age { get; set; } = 12;
    /// <summary>Порожня множина = платформа не обмежується.</summary>
    public HashSet<Platform> Platforms { get; set; } = new();
    public ModePreference Mode { get; set; } = ModePreference.Any;
    public int AvailableMinutes { get; set; } = 45;
    public bool OnlyFree { get; set; }
    /// <summary>Пріоритет навички, 0-5. 0 = навичка не цікавить.</summary>
    public Dictionary<Skill, int> SkillPriorities { get; set; } = new();

    public int Priority(Skill s) => SkillPriorities.TryGetValue(s, out var v) ? v : 0;

    public IReadOnlyList<Skill> TargetSkills =>
        SkillPriorities.Where(p => p.Value > 0).OrderByDescending(p => p.Value).Select(p => p.Key).ToList();
}
