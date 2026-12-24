using Godot;
using Microsoft.Extensions.DependencyInjection;
using Runepawn.Client.App;
using Runepawn.Client.ShopView;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.Tests.ShopView;

/// <summary>What the shop gets from App and Network, with <see cref="FakeShop"/> in place of the server.</summary>
internal static class ShopHarness
{
    private static bool _textsLoaded;

    public static ShopScreen Create(FakeShop shop, IClientEventBus events, TimeProvider? time = null)
    {
        LoadTexts();
        var services = new ServiceCollection()
            .AddSingleton<ILoadoutClient>(shop)
            .AddSingleton<IEconomyClient>(shop)
            .AddSingleton<ILocalizer, Texts>()
            .AddSingleton(events);
        if (time is not null) services.AddSingleton(time);
        var screen = GD.Load<PackedScene>("res://Modules/ShopView/ShopScreen.tscn").Instantiate<ShopScreen>();
        screen.Initialize(services.BuildServiceProvider());
        return screen;
    }

    /// <summary>Gives the texts of the module, of App and of the characters to Godot, once per run.</summary>
    private static void LoadTexts()
    {
        if (_textsLoaded) return;
        _textsLoaded = true;
        foreach (var locale in new[] { "pl", "en" })
        {
            var translation = new Translation { Locale = locale };
            foreach (var folder in new[] { "res://App/Translations", "res://Ui/Translations", "res://Modules/ShopView/Translations" })
                foreach (var (key, text) in Json.ParseString(FileAccess.GetFileAsString($"{folder}/{locale}.json")).AsGodotDictionary<string, string>())
                    translation.AddMessage(key, text);
            foreach (var (key, text) in CharacterTexts.Load(locale)) translation.AddMessage(key, text);
            TranslationServer.AddTranslation(translation);
        }
    }

    private sealed class Texts : ILocalizer
    {
        public string Translate(string key, params object[] args) => string.Format(TranslationServer.Translate(key).ToString(), args);
    }
}
