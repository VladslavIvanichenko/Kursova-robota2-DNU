using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using EduGames.Core;

namespace EduGames.Desktop;

/// <summary>Повзунок пріоритету однієї навички (0-5) у профілі користувача.</summary>
public sealed class SkillInput : INotifyPropertyChanged
{
    private double _value;

    public SkillInput(Skill skill)
    {
        Skill = skill;
        Name = skill.Ua();
    }

    public Skill Skill { get; }
    public string Name { get; }

    public double Value
    {
        get => _value;
        set
        {
            if (_value == value) return;
            _value = value;
            OnChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

/// <summary>Навичка гри у вигляді позначки: назва і рівень точками. IsTarget - збігається з цілями користувача.</summary>
public sealed record SkillPip(string Label, bool IsTarget);

/// <summary>Картка рекомендованої гри.</summary>
public sealed class ResultVm
{
    public int Rank { get; init; }
    public string Name { get; init; } = "";
    public string Meta { get; init; } = "";
    public string Description { get; init; } = "";
    public string ScoreText { get; init; } = "";
    public double ScorePercent { get; init; }
    public IReadOnlyList<SkillPip> Skills { get; init; } = Array.Empty<SkillPip>();
    public string Explanation { get; init; } = "";

    public static ResultVm From(RecommendationResult r, int rank, UserProfile user)
    {
        var g = r.Game;
        var pips = g.Skills
            .Where(kv => kv.Value > 0)
            .OrderByDescending(kv => user.Priority(kv.Key) > 0)
            .ThenByDescending(kv => kv.Value)
            .Select(kv => new SkillPip($"{kv.Key.Ua()} {Dots(kv.Value)}", user.Priority(kv.Key) > 0))
            .ToList();

        return new ResultVm
        {
            Rank = rank,
            Name = g.Name,
            Meta = $"{g.Genre}; {string.Join(", ", g.Platforms)}; {AgeText(g)}; ~{g.SessionMinutes} хв; {g.Mode.Ua().ToLowerInvariant()}",
            Description = g.Description,
            ScorePercent = Math.Round(r.Score * 100),
            ScoreText = $"{Math.Round(r.Score * 100)}%",
            Skills = pips,
            Explanation = string.Join(Environment.NewLine, r.Explanation.Select(line => "- " + line))
        };
    }

    public static string AgeText(Game g) => g.MaxAge >= 99 ? $"від {g.MinAge} р." : $"{g.MinAge}-{g.MaxAge} р.";

    private static string Dots(int level) => new string('●', level) + new string('○', 5 - level);
}

/// <summary>Рядок у списку відхилених ігор разом із причинами (пояснення роботи правил-обмежень).</summary>
public sealed class RejectedVm
{
    public string Name { get; init; } = "";
    public string Line { get; init; } = "";

    public static RejectedVm From(RejectedGame r) => new()
    {
        Name = r.Game.Name,
        Line = $"{r.Game.Name} [{string.Join(", ", r.RuleIds)}]: {string.Join("; ", r.Reasons)}"
    };
}

/// <summary>Рядок таблиці «База знань».</summary>
public sealed class GameRow
{
    public string Name { get; init; } = "";
    public string Genre { get; init; } = "";
    public string AgeRange { get; init; } = "";
    public string PlatformsText { get; init; } = "";
    public int Minutes { get; init; }
    public string ModeText { get; init; } = "";
    public string FreeText { get; init; } = "";
    public string Rating { get; init; } = "";

    public static GameRow From(Game g) => new()
    {
        Name = g.Name,
        Genre = g.Genre,
        AgeRange = ResultVm.AgeText(g),
        PlatformsText = string.Join(", ", g.Platforms),
        Minutes = g.SessionMinutes,
        ModeText = g.Mode.Ua(),
        FreeText = g.HasFreeVersion ? "так" : "ні",
        Rating = g.Rating.ToString("0.0", CultureInfo.InvariantCulture)
    };
}

/// <summary>Рядок списку правил у вкладці «База знань».</summary>
public sealed class RuleRow
{
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";

    public static RuleRow From(ProductionRule r) => new()
    {
        Title = $"{r.Id} - {(r.Kind == RuleKind.Exclude ? "правило-обмеження" : "правило-бонус")}",
        Text = r.Text
    };
}
