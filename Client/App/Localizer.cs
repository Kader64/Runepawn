using System.Globalization;
using Godot;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>
/// Puts the texts into Godot's TranslationServer, so a key typed into a Label or Button in a scene
/// is translated by Godot and follows a language change without any code.
/// </summary>
internal sealed class Localizer : ILocalizer
{
    private static readonly string[] Locales = ["pl", "en"];

    public void Load(IEnumerable<string> folders)
    {
        var folderList = folders.ToList();
        foreach (var locale in Locales)
        {
            var translation = new Translation { Locale = locale };
            var characters = CharacterTexts.Load(locale);
            foreach (var (key, text) in characters) translation.AddMessage(key, text);
            var loaded = new HashSet<string>(characters.Keys);
            foreach (var folder in folderList)
            {
                var path = $"{folder.TrimEnd('/')}/{locale}.json";
                if (!FileAccess.FileExists(path))
                {
                    GD.PushError($"Missing translation file {path}.");
                    continue;
                }

                foreach (var (key, text) in TranslationFile.Parse(FileAccess.GetFileAsString(path)))
                {
                    if (!loaded.Add(key)) GD.PushError($"Translation key {key} from {path} is already used by another module.");
                    translation.AddMessage(key, text);
                }
            }

            TranslationServer.AddTranslation(translation);
        }
    }

    public static void Use(Language language) =>
        TranslationServer.SetLocale(language == Language.Polish ? "pl" : "en");

    /// <summary>Language for the first start, before the player has saved any settings.</summary>
    public static Language SystemLanguage() => OS.GetLocaleLanguage() == "pl" ? Language.Polish : Language.English;

    public string Translate(string key, params object[] args)
    {
        var text = TranslationServer.Translate(key).ToString();
        return args.Length == 0
            ? text
            : string.Format(CultureInfo.GetCultureInfo(TranslationServer.GetLocale()), text, args);
    }
}
