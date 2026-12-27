using System.Collections.ObjectModel;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Model;
using Spamik.Core.Rules;
using Spamik.Core.Statistics;
using Spamik.Core.Storage;
using Spamik.Shared.Resources;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Table of all rules with their statistics.</summary>
[GenerateViewModel]
internal sealed partial class RulesViewModel
{
    private readonly RuleStore rules;
    private readonly StatisticsStore statistics;
    private readonly IDialogs dialogs;

    [GenerateProperty]
    private RuleRow? currentRow;

    public RulesViewModel(AppServices services, IDialogs dialogs)
    {
        this.dialogs = dialogs;
        rules = services.Rules;
        statistics = services.Statistics;
        Settings = services.Settings;
        Editor = new RuleEditorViewModel(rules, Settings, dialogs, services.GetStoredMessages);

        var thread = new UiThread();
        rules.Changed += (_, _) => thread.Post(Refresh);
        statistics.Changed += (_, _) => thread.Post(Refresh);
        Refresh();
    }

    public SettingsStore Settings { get; }

    public ObservableCollection<RuleRow> Rows { get; } = [];

    public RuleEditorViewModel Editor { get; }

    /// <summary>Updates the numbers, which change also when a new day starts.</summary>
    public void Refresh()
    {
        var current = rules.Current.Rules.ToDictionary(rule => rule.Number);
        foreach (var row in Rows.Where(row => !current.ContainsKey(row.Number)).ToList())
        {
            Rows.Remove(row);
        }

        var unused = rules.FindUnused().Select(rule => rule.Number).ToHashSet();
        foreach (var rule in current.Values)
        {
            var row = Rows.FirstOrDefault(row => row.Number == rule.Number);
            if (row is null)
            {
                Rows.Add(row = new RuleRow(rule.Number));
            }

            row.Update(rule, statistics, unused.Contains(rule.Number));
        }

        if (!Editor.HasChanges)
        {
            Editor.ShowRule(CurrentRow?.Number);
        }

        PropertyChanged?.Invoke(this, new(nameof(Rows)));
    }

    private void OnCurrentRowChanged()
    {
        if (!Editor.HasChanges)
        {
            Editor.ShowRule(CurrentRow?.Number);
        }
    }

    [GenerateCommand]
    private async void DeleteUnused()
    {
        var unused = rules.FindUnused().Select(rule => rule.Number).ToList();
        if (await Editor.ConfirmDiscardAsync()
            && await dialogs.ConfirmAsync(Labels.Format(Strings.ConfirmDeleteUnusedRules, unused.Count, Labels.Join(unused))))
        {
            rules.Delete(unused);
        }
    }

    private bool CanDeleteUnused() => Rows.Any(row => row.IsUnused);
}

/// <summary>Rule in the rule table.</summary>
[GenerateViewModel]
internal sealed partial class RuleRow(int number)
{
    [GenerateProperty]
    private bool isEnabled;

    [GenerateProperty]
    private string description = "";

    [GenerateProperty]
    private int week;

    [GenerateProperty]
    private int month;

    [GenerateProperty]
    private int quarter;

    [GenerateProperty]
    private DateTime? lastMatch;

    [GenerateProperty]
    private DateTime createdAt;

    [GenerateProperty]
    private DateTime modifiedAt;

    /// <summary>The rule has not matched any message for 90 days.</summary>
    [GenerateProperty]
    private bool isUnused;

    public int Number { get; } = number;

    public void Update(SpamRule rule, StatisticsStore statistics, bool isRuleUnused)
    {
        IsEnabled = rule.IsEnabled;
        Description = Labels.Describe(rule);
        Week = statistics.Count(Number, 7);
        Month = statistics.Count(Number, 30);
        Quarter = statistics.Count(Number, StatisticsStore.RetentionDays);
        LastMatch = statistics.GetLastMatch(Number)?.ToDateTime(TimeOnly.MinValue);
        CreatedAt = rule.CreatedAt.LocalDateTime;
        ModifiedAt = rule.ModifiedAt.LocalDateTime;
        IsUnused = isRuleUnused;
    }
}
