using CommunityToolkit.Mvvm.ComponentModel;

namespace Claudestrap.UI.ViewModels.Installer
{
    public sealed partial class ExecutorOption : ObservableObject
    {
        [ObservableProperty] private string _tag = "";
        [ObservableProperty] private bool _isPinned;

        public string? Title { get; init; }
        public string Name { get; init; } = "";
        public bool IsInfo { get; init; }
        public bool CanPin => Title is not null;

        public override string ToString() => Title is null ? "Sync off" : $"Sync: {Title}";
    }
}
