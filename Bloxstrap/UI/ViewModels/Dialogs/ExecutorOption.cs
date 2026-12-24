using CommunityToolkit.Mvvm.ComponentModel;

namespace Claudestrap.UI.ViewModels.Installer
{
    public sealed partial class ExecutorOption : ObservableObject
    {
        [ObservableProperty] private string _tag = "";

        public string? Title { get; init; }
        public string Name { get; init; } = "";
        public bool IsInfo { get; init; }

        public override string ToString() => Title is null ? "Sync off" : $"Sync: {Title}";
    }
}
