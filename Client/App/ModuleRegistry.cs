using Microsoft.Extensions.DependencyInjection;
using Runepawn.Contracts.Client;

namespace Runepawn.Client.App;

/// <summary>Everything a module gives to App: services, screens and translations.</summary>
internal sealed class ModuleRegistry(IServiceCollection services, Uri serverUrl)
{
    private readonly Dictionary<ScreenId, string> _screens = [];
    private readonly List<string> _translationFolders = [];

    /// <summary>Services that implement interfaces from Contracts. Register them as singletons.</summary>
    public IServiceCollection Services { get; } = services;

    /// <summary>Address of the game server, without a path. Network needs it.</summary>
    public Uri ServerUrl { get; } = serverUrl;

    public IReadOnlyDictionary<ScreenId, string> Screens => _screens;
    public IReadOnlyList<string> TranslationFolders => _translationFolders;

    /// <param name="scenePath">A <c>res://</c> path. The root node of the scene must implement <see cref="IScreen"/>.</param>
    public void AddScreen(ScreenId screen, string scenePath)
    {
        if (!_screens.TryAdd(screen, scenePath))
            throw new InvalidOperationException($"Screen {screen} is already registered as {_screens[screen]}.");
    }

    /// <param name="folder">A <c>res://</c> folder with <c>pl.json</c> and <c>en.json</c>.</param>
    public void AddTranslations(string folder) => _translationFolders.Add(folder);
}
