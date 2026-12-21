using System.Globalization;

namespace EduGames.Core;

/// <summary>Ваги складових оцінки гри. Сума ваг (0,92) + максимальні бонуси B1 і B2 (0,08) = 1,00, тому оцінка не виходить за межі 0-1.</summary>
public sealed class ScoringWeights
{
    public double Skills { get; init; } = 0.62;
    public double Time { get; init; } = 0.15;
    public double Rating { get; init; } = 0.15;
}

public sealed record SkillContribution(Skill Skill, int Priority, int Level);

public sealed class RecommendationResult
{
    public required Game Game { get; init; }
    public double Score { get; init; }
    public double SkillScore { get; init; }
    public double TimeFit { get; init; }
    public double RatingScore { get; init; }
    public double Bonus { get; init; }
    public List<SkillContribution> Contributions { get; init; } = new();
    public List<string> FiredRules { get; init; } = new();
    public List<string> Explanation { get; init; } = new();
}

public sealed class RejectedGame
{
    public required Game Game { get; init; }
    public List<string> RuleIds { get; init; } = new();
    public List<string> Reasons { get; init; } = new();
}

public sealed class RecommendationReport
{
    public List<RecommendationResult> Recommended { get; set; } = new();
    public List<RejectedGame> Rejected { get; init; } = new();
}

/// <summary>
/// Механізм виведення. Етап 1 - прямий ланцюжок: усі правила застосовуються до пари
/// (гра, користувач), правила-обмеження відсіюють ігри. Етап 2 - оцінювання ігор, що залишилися.
/// </summary>
public sealed class InferenceEngine
{
    private readonly IReadOnlyList<ProductionRule> _rules;
    private readonly ScoringWeights _w;

    public InferenceEngine(IReadOnlyList<ProductionRule>? rules = null, ScoringWeights? weights = null)
    {
        _rules = rules ?? RuleBase.All;
        _w = weights ?? new ScoringWeights();
    }

    public RecommendationReport Recommend(IEnumerable<Game> games, UserProfile user, int maxResults = 10)
    {
        var report = new RecommendationReport();
        var scored = new List<RecommendationResult>();

        foreach (var game in games)
        {
            // Етап 1: правила-обмеження
            var fired = _rules.Where(r => r.Kind == RuleKind.Exclude && r.Condition(game, user)).ToList();
            if (fired.Count > 0)
            {
                report.Rejected.Add(new RejectedGame
                {
                    Game = game,
                    RuleIds = fired.Select(r => r.Id).ToList(),
                    Reasons = fired.Select(r => r.Explain(game, user)).ToList()
                });
                continue;
            }

            // Етап 2: оцінювання
            scored.Add(Score(game, user));
        }

        report.Recommended = scored
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.Game.Rating)
            .Take(maxResults)
            .ToList();
        return report;
    }

    private RecommendationResult Score(Game g, UserProfile u)
    {
        var targets = u.TargetSkills;
        var contributions = targets.Select(s => new SkillContribution(s, u.Priority(s), g.SkillLevel(s))).ToList();

        // S = sum(w_i * s_i) / (5 * sum(w_i)); без обраних навичок - середній рівень по всіх навичках
        double skillScore = contributions.Count > 0
            ? contributions.Sum(c => (double)c.Priority * c.Level) / (5.0 * contributions.Sum(c => c.Priority))
            : Enum.GetValues<Skill>().Average(s => g.SkillLevel(s)) / 5.0;

        double timeFit = u.AvailableMinutes <= 0 ? 0
            : g.SessionMinutes <= u.AvailableMinutes ? 1.0 : (double)u.AvailableMinutes / g.SessionMinutes;
        double ratingScore = g.Rating / 10.0;

        var bonusRules = _rules.Where(r => r.Kind == RuleKind.Bonus && r.Condition(g, u)).ToList();
        double bonus = bonusRules.Sum(r => r.Bonus);

        double score = Math.Clamp(_w.Skills * skillScore + _w.Time * timeFit + _w.Rating * ratingScore + bonus, 0, 1);

        var explanation = new List<string>
        {
            $"Збіг за обраними навичками: {Pct(skillScore)} (внесок у підсумок - вага {Pct(_w.Skills)})."
        };
        explanation.AddRange(contributions.Select(c =>
            $"{c.Skill.Ua()}: ваш пріоритет {c.Priority}/5, у грі {c.Level}/5."));
        explanation.Add(g.SessionMinutes <= u.AvailableMinutes
            ? $"Типова сесія ~{g.SessionMinutes} хв вміщується у ваш час ({u.AvailableMinutes} хв)."
            : $"Типова сесія ~{g.SessionMinutes} хв довша за ваш час ({u.AvailableMinutes} хв), тому оцінку знижено.");
        explanation.Add($"Експертний рейтинг гри: {g.Rating.ToString("0.0", CultureInfo.InvariantCulture)}/10.");
        explanation.AddRange(bonusRules.Select(r => $"Правило {r.Id}: {r.Explain(g, u)} (+{r.Bonus.ToString("0.00", CultureInfo.InvariantCulture)})."));

        return new RecommendationResult
        {
            Game = g,
            Score = score,
            SkillScore = skillScore,
            TimeFit = timeFit,
            RatingScore = ratingScore,
            Bonus = bonus,
            Contributions = contributions,
            FiredRules = bonusRules.Select(r => r.Id).ToList(),
            Explanation = explanation
        };
    }

    private static string Pct(double x) => $"{Math.Round(x * 100)}%";
}
