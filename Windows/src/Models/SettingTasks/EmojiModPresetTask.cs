using System.Windows;

using Claudestrap.Models.SettingTasks.Base;

namespace Claudestrap.Models.SettingTasks
{
    public class EmojiModPresetTask : EnumBaseTask<EmojiType>
    {
        private string _filePath => Path.Combine(Paths.Mods, @"content\fonts\TwemojiMozilla.ttf");

        private IEnumerable<KeyValuePair<EmojiType, string>>? QueryCurrentValue()
        {
            if (!File.Exists(_filePath))
                return null;

            string hash = MD5Hash.FromFile(_filePath);

            return EmojiTypeEx.Hashes.Where(x => string.Equals(x.Value, hash, StringComparison.OrdinalIgnoreCase));
        }

        public EmojiModPresetTask() : base("ModPreset", "EmojiFont")
        {
            var query = QueryCurrentValue();

            if (query is not null)
                OriginalState = query.FirstOrDefault().Key;
        }

        public override async void Execute()
        {
            const string LOG_IDENT = "EmojiModPresetTask::Execute";

            var query = QueryCurrentValue();

            if (NewState != EmojiType.Default && (query is null || query.FirstOrDefault().Key != NewState))
            {
                try
                {
                    var response = await App.HttpClient.GetAsync(NewState.GetUrl());

                    response.EnsureSuccessStatusCode();

                    byte[] font = await response.Content.ReadAsByteArrayAsync();
                    if (!string.Equals(MD5Hash.FromBytes(font), NewState.GetHash(), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("The emoji font is damaged.");

                    Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
                    await File.WriteAllBytesAsync(_filePath, font);

                    OriginalState = NewState;
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException(LOG_IDENT, ex);

                    Frontend.ShowConnectivityDialog(
                        String.Format(Strings.Dialog_Connectivity_UnableToConnect, "GitHub"),
                        $"{Strings.Menu_Mods_Presets_EmojiType_Error}\n\n{Strings.Dialog_Connectivity_TryAgainLater}",
                        MessageBoxImage.Warning,
                        ex
                    );
                }
            }
            else if (NewState == EmojiType.Default && query is not null)
            {
                Filesystem.AssertReadOnly(_filePath);
                File.Delete(_filePath);

                OriginalState = NewState;
            }
        }
    }
}
