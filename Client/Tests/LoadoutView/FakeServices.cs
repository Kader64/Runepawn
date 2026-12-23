using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.LoadoutView;

/// <summary>What LoadoutView gets from App, without App and Network.</summary>
internal static class FakeServices
{
    public static ServiceProvider Create(ILoadoutClient client, IScreenNavigator navigator) => new ServiceCollection()
        .AddSingleton(client)
        .AddSingleton(navigator)
        .AddSingleton<ILocalizer, FakeLocalizer>()
        .BuildServiceProvider();

    private static bool _textsLoaded;

    /// <summary>Gives the module's own texts to Godot, once per run.</summary>
    public static void LoadTexts()
    {
        if (_textsLoaded) return;
        _textsLoaded = true;
        foreach (var locale in new[] { "pl", "en" })
        {
            var translation = new Translation { Locale = locale };
            foreach (var folder in new[] { "res://App/Translations", "res://Modules/LoadoutView/Translations" })
            {
                var texts = Json.ParseString(FileAccess.GetFileAsString($"{folder}/{locale}.json")).AsGodotDictionary<string, string>();
                foreach (var (key, text) in texts) translation.AddMessage(key, text);
            }
            foreach (var (key, text) in CharacterTexts.Load(locale)) translation.AddMessage(key, text);
            TranslationServer.AddTranslation(translation);
        }
    }
}

internal sealed class FakeLocalizer : ILocalizer
{
    public string Translate(string key, params object[] args) =>
        string.Format(TranslationServer.Translate(key).ToString(), args);
}

internal sealed class FakeNavigator(ScreenId current) : IScreenNavigator
{
    public ScreenId Current { get; private set; } = current;
    public void Show(ScreenId screen) => Current = screen;
    public void MountTab(ScreenId screen, string containerNodePath) => throw new NotSupportedException();
}
