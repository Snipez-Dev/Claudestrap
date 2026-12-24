using System.ComponentModel;

namespace Claudestrap.Ui;

public enum Mark { None, Warn, Bad }

public class Choice(string id, string name, bool isAccount = false) : INotifyPropertyChanged
{
    public const string Add = "+";

    public string Id { get; } = id;
    public string Name { get; } = name;
    public bool IsAccount { get; } = isAccount;
    public string Tag { get; private set; } = "";
    public bool IsWarn { get; private set; }
    public bool IsBad { get; private set; }
    public bool CanRelogin { get; private set; }
    public bool HasTag => Tag.Length > 0;

    public event PropertyChangedEventHandler? PropertyChanged;

    public Choice Set(string tag, Mark mark = Mark.None, bool relogin = false)
    {
        Tag = tag;
        IsWarn = mark == Mark.Warn;
        IsBad = mark == Mark.Bad;
        CanRelogin = relogin;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
        return this;
    }
}
