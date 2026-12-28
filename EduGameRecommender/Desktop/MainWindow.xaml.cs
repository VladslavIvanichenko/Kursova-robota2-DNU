using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using EduGames.Core;

namespace EduGames.Desktop;

public partial class MainWindow : Window
{
    private readonly List<Game> _games;
    private readonly InferenceEngine _engine = new();
    private readonly ObservableCollection<SkillInput> _skills = new();

    private const string DefaultStatus =
        "Вкажіть вік, платформи та навички ліворуч і натисніть «Підібрати ігри».";

    public MainWindow()
    {
        InitializeComponent();

        _games = LoadGames();

        foreach (var skill in Enum.GetValues<Skill>())
            _skills.Add(new SkillInput(skill));
        SkillsList.ItemsSource = _skills;

        GamesGrid.ItemsSource = _games.Select(GameRow.From).ToList();
        RulesList.ItemsSource = RuleBase.All.Select(RuleRow.From).ToList();
    }

    /// <summary>Спочатку шукається games.json поруч із exe (можна редагувати без перекомпіляції), інакше береться вбудована база.</summary>
    private static List<Game> LoadGames()
    {
        var external = Path.Combine(AppContext.BaseDirectory, "games.json");
        if (File.Exists(external))
        {
            try
            {
                return GameRepository.LoadFromFile(external);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не вдалося прочитати games.json:\n{ex.Message}\n\nВикористано вбудовану базу ігор.",
                    "Помилка бази ігор", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        return GameRepository.LoadEmbedded();
    }

    private UserProfile BuildProfile()
    {
        var profile = new UserProfile
        {
            Age = (int)AgeSlider.Value,
            AvailableMinutes = (int)TimeSlider.Value,
            OnlyFree = FreeCheck.IsChecked == true,
            Mode = ModeBox.SelectedIndex switch
            {
                1 => ModePreference.Single,
                2 => ModePreference.Multi,
                _ => ModePreference.Any
            }
        };

        foreach (var box in PlatformPanel.Children.OfType<CheckBox>().Where(c => c.IsChecked == true))
            profile.Platforms.Add(Enum.Parse<Platform>((string)box.Tag));

        foreach (var s in _skills.Where(s => s.Value > 0))
            profile.SkillPriorities[s.Skill] = (int)s.Value;

        return profile;
    }

    private void OnRecommend(object sender, RoutedEventArgs e)
    {
        var profile = BuildProfile();

        if (profile.TargetSkills.Count == 0)
        {
            StatusText.Text = "Оберіть хоча б одну навичку: перетягніть її повзунок праворуч від 0.";
            return;
        }

        var report = _engine.Recommend(_games, profile);

        ResultsList.ItemsSource = report.Recommended
            .Select((r, i) => ResultVm.From(r, i + 1, profile))
            .ToList();

        RejectedList.ItemsSource = report.Rejected.Select(RejectedVm.From).ToList();
        RejectedExpander.Header = $"Відхилені ігри ({report.Rejected.Count})";
        RejectedExpander.Visibility = report.Rejected.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        int passed = _games.Count - report.Rejected.Count;
        StatusText.Text = report.Recommended.Count == 0
            ? "Підходящих ігор не знайдено. Спробуйте обрати більше платформ, збільшити час або зняти обмеження."
            : $"Пройшли відбір: {passed}. Показано найкращих: {report.Recommended.Count}. Відхилено правилами: {report.Rejected.Count}.";
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        AgeSlider.Value = 12;
        TimeSlider.Value = 45;
        FreeCheck.IsChecked = false;
        ModeBox.SelectedIndex = 0;

        foreach (var box in PlatformPanel.Children.OfType<CheckBox>())
            box.IsChecked = false;
        foreach (var s in _skills)
            s.Value = 0;

        ResultsList.ItemsSource = null;
        RejectedList.ItemsSource = null;
        RejectedExpander.Visibility = Visibility.Collapsed;
        StatusText.Text = DefaultStatus;
    }
}
