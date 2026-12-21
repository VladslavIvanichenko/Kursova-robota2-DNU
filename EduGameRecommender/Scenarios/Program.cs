using System.Text;
using EduGames.Core;

// Тестові сценарії для розділу 4: запуск без графічного інтерфейсу, вивід у консоль.
Console.OutputEncoding = Encoding.UTF8;

var games = GameRepository.LoadEmbedded();
var engine = new InferenceEngine();

var scenarios = new (string Title, UserProfile Profile)[]
{
    ("1. Дитина 9 років, математика, лише безкоштовні, телефон",
        new UserProfile { Age = 9, Platforms = { Platform.Mobile, Platform.Web }, OnlyFree = true, AvailableMinutes = 25,
            SkillPriorities = { [Skill.Math] = 5, [Skill.Logic] = 3 } }),

    ("2. Підліток 15 років, ПК, логіка і планування, година часу",
        new UserProfile { Age = 15, Platforms = { Platform.PC }, AvailableMinutes = 60,
            SkillPriorities = { [Skill.Logic] = 5, [Skill.Planning] = 4, [Skill.Spatial] = 3 } }),

    ("3. Дорослий 30 років, телефон, пам’ять і увага, 10 хвилин, безкоштовно",
        new UserProfile { Age = 30, Platforms = { Platform.Mobile }, OnlyFree = true, AvailableMinutes = 10,
            SkillPriorities = { [Skill.Memory] = 5, [Skill.Attention] = 4 } }),

    ("4. Дитина 7 років, Switch, креативність і просторове мислення",
        new UserProfile { Age = 7, Platforms = { Platform.Switch }, AvailableMinutes = 45,
            SkillPriorities = { [Skill.Creativity] = 5, [Skill.Spatial] = 3 } }),

    ("5. Компанія друзів 16 років, ПК або консолі, лише мультиплеєр, увага і мови",
        new UserProfile { Age = 16, Platforms = { Platform.PC, Platform.PlayStation, Platform.Xbox }, Mode = ModePreference.Multi,
            AvailableMinutes = 30, SkillPriorities = { [Skill.Attention] = 5, [Skill.Language] = 4 } }),

    ("6. Дитина 4 роки, ПК, планування (порожній результат)",
        new UserProfile { Age = 4, Platforms = { Platform.PC }, AvailableMinutes = 60,
            SkillPriorities = { [Skill.Planning] = 5 } }),
};

Console.WriteLine($"База знань: {games.Count} ігор, {RuleBase.All.Count} правил.\n");

foreach (var (title, profile) in scenarios)
{
    var report = engine.Recommend(games, profile, maxResults: 5);
    Console.WriteLine(new string('=', 70));
    Console.WriteLine(title);
    Console.WriteLine($"Рекомендовано: {report.Recommended.Count}, відхилено правилами: {report.Rejected.Count}");
    Console.WriteLine(new string('-', 70));

    if (report.Recommended.Count == 0)
        Console.WriteLine("Підходящих ігор не знайдено. Спробуйте послабити обмеження.");

    int i = 1;
    foreach (var r in report.Recommended)
        Console.WriteLine($"{i++}. {r.Game.Name,-40} {r.Score,6:P0}  (навички {r.SkillScore:P0}, час {r.TimeFit:P0}, бонус {r.Bonus:0.00}; правила: {(r.FiredRules.Count == 0 ? "-" : string.Join(",", r.FiredRules))})");

    var byRule = report.Rejected.SelectMany(x => x.RuleIds).GroupBy(id => id).OrderBy(g => g.Key)
        .Select(g => $"{g.Key}={g.Count()}");
    Console.WriteLine("Відхилення за правилами: " + string.Join(", ", byRule));
    Console.WriteLine();
}
