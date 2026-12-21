namespace EduGames.Core;

public enum RuleKind
{
    /// <summary>Правило-обмеження: ЯКЩО умова, ТО виключити гру з розгляду.</summary>
    Exclude,
    /// <summary>Правило-бонус: ЯКЩО умова, ТО додати бонус до оцінки гри.</summary>
    Bonus
}

/// <summary>Продукційне правило виду «ЯКЩО антецедент ТО консеквент».</summary>
public sealed class ProductionRule
{
    public required string Id { get; init; }
    public required RuleKind Kind { get; init; }
    /// <summary>Текстовий запис правила для показу користувачу.</summary>
    public required string Text { get; init; }
    /// <summary>Антецедент: true, якщо правило спрацьовує для пари (гра, користувач).</summary>
    public required Func<Game, UserProfile, bool> Condition { get; init; }
    /// <summary>Пояснення (причина виключення або примітка до бонусу).</summary>
    public required Func<Game, UserProfile, string> Explain { get; init; }
    /// <summary>Величина бонусу для правил типу Bonus.</summary>
    public double Bonus { get; init; }
}

public static class RuleBase
{
    private const int MinRelevantLevel = 2;

    private static IEnumerable<Skill> TopPrioritySkills(UserProfile u)
    {
        var max = u.SkillPriorities.Values.DefaultIfEmpty(0).Max();
        return max == 0 ? Enumerable.Empty<Skill>() : u.SkillPriorities.Where(p => p.Value == max).Select(p => p.Key);
    }

    public static IReadOnlyList<ProductionRule> All { get; } = new List<ProductionRule>
    {
        new()
        {
            Id = "E1", Kind = RuleKind.Exclude,
            Text = "ЯКЩО вік користувача менший за мінімальний вік гри, ТО виключити гру",
            Condition = (g, u) => u.Age < g.MinAge,
            Explain = (g, u) => $"вік {u.Age} менший за рекомендований мінімум ({g.MinAge}+)"
        },
        new()
        {
            Id = "E2", Kind = RuleKind.Exclude,
            Text = "ЯКЩО вік користувача більший за максимальний вік гри, ТО виключити гру",
            Condition = (g, u) => u.Age > g.MaxAge,
            Explain = (g, u) => $"гра розрахована на вік до {g.MaxAge} років"
        },
        new()
        {
            Id = "E3", Kind = RuleKind.Exclude,
            Text = "ЯКЩО користувач обрав платформи І гра недоступна на жодній із них, ТО виключити гру",
            Condition = (g, u) => u.Platforms.Count > 0 && !g.Platforms.Any(u.Platforms.Contains),
            Explain = (g, u) => $"доступна лише на: {string.Join(", ", g.Platforms)}"
        },
        new()
        {
            Id = "E4", Kind = RuleKind.Exclude,
            Text = "ЯКЩО користувачу потрібна безкоштовна гра І безкоштовної версії немає, ТО виключити гру",
            Condition = (g, u) => u.OnlyFree && !g.HasFreeVersion,
            Explain = (g, u) => "немає безкоштовної версії"
        },
        new()
        {
            Id = "E5", Kind = RuleKind.Exclude,
            Text = "ЯКЩО режим гри суперечить побажанню користувача, ТО виключити гру",
            Condition = (g, u) => (u.Mode == ModePreference.Single && g.Mode == GameMode.Multi)
                               || (u.Mode == ModePreference.Multi && g.Mode == GameMode.Single),
            Explain = (g, u) => $"режим гри «{g.Mode.Ua()}» не збігається з побажанням"
        },
        new()
        {
            Id = "E6", Kind = RuleKind.Exclude,
            Text = "ЯКЩО типова сесія гри довша за 1,5 доступного часу користувача, ТО виключити гру",
            Condition = (g, u) => g.SessionMinutes > u.AvailableMinutes * 1.5,
            Explain = (g, u) => $"типова сесія ~{g.SessionMinutes} хв, а доступно {u.AvailableMinutes} хв"
        },
        new()
        {
            Id = "E7", Kind = RuleKind.Exclude,
            Text = $"ЯКЩО жодна з навичок, обраних користувачем, не розвивається грою на рівні {MinRelevantLevel} і вище, ТО виключити гру",
            Condition = (g, u) => u.TargetSkills.Count > 0 && !u.TargetSkills.Any(s => g.SkillLevel(s) >= MinRelevantLevel),
            Explain = (g, u) => "не розвиває жодної з обраних навичок на достатньому рівні"
        },
        new()
        {
            Id = "B1", Kind = RuleKind.Bonus, Bonus = 0.05,
            Text = "ЯКЩО гра розвиває найпріоритетнішу навичку користувача на рівні 4-5, ТО додати бонус +0,05",
            Condition = (g, u) => TopPrioritySkills(u).Any(s => g.SkillLevel(s) >= 4),
            Explain = (g, u) => "сильно розвиває найпріоритетнішу навичку: " +
                string.Join(", ", TopPrioritySkills(u).Where(s => g.SkillLevel(s) >= 4).Select(s => s.Ua()))
        },
        new()
        {
            Id = "B2", Kind = RuleKind.Bonus, Bonus = 0.03,
            Text = "ЯКЩО гра розвиває щонайменше три обрані навички на рівні 3 і вище, ТО додати бонус +0,03",
            Condition = (g, u) => u.TargetSkills.Count(s => g.SkillLevel(s) >= 3) >= 3,
            Explain = (g, u) => "комплексний розвиток: щонайменше три з обраних навичок на рівні 3+"
        },
    };
}
