using System.Collections.ObjectModel;
using DevExpress.Mvvm.CodeGenerators;
using Spamik.Core.Rules;
using Spamik.Shared.Services;

namespace Spamik.Shared.ViewModels;

/// <summary>Addresses and domains that no rule may classify as spam.</summary>
[GenerateViewModel]
internal sealed partial class TrustedSendersViewModel
{
    private readonly RuleStore rules;

    [GenerateProperty]
    private string? newSender;

    [GenerateProperty]
    private string? currentSender;

    public TrustedSendersViewModel(AppServices services)
    {
        rules = services.Rules;
        var thread = new UiThread();
        rules.Changed += (_, _) => thread.Post(Refresh);
        Refresh();
    }

    public ObservableCollection<string> Senders { get; } = [];

    private void Refresh()
    {
        if (Senders.SequenceEqual(rules.Current.TrustedSenders))
        {
            return;
        }

        Senders.Clear();
        foreach (var sender in rules.Current.TrustedSenders)
        {
            Senders.Add(sender);
        }

        PropertyChanged?.Invoke(this, new(nameof(Senders)));
    }

    [GenerateCommand]
    private void Add()
    {
        rules.AddTrustedSender(NewSender!);
        NewSender = null;
    }

    private bool CanAdd() => TrustedSender.Parse(NewSender) is not null;

    [GenerateCommand]
    private void Delete() => rules.RemoveTrustedSender(CurrentSender!);

    private bool CanDelete() => CurrentSender is not null;
}
