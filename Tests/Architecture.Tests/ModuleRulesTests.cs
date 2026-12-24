using Xunit;

namespace Runepawn.Architecture.Tests;

public sealed class ModuleRulesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("runepawn-arch-").FullName;

    public ModuleRulesTests() => Write("Shared/Contracts/Runepawn.Contracts.csproj", "<Project />");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Repository_follows_the_rules()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Runepawn.slnx")))
            directory = directory.Parent;

        Assert.NotNull(directory);
        Assert.Empty(ModuleRules.FindViolations(directory.FullName));
    }

    [Fact]
    public void Module_may_use_contracts_and_itself()
    {
        Write("Server/Modules/Bot/Runepawn.Server.Bot.csproj", Reference("../../../Shared/Contracts/Runepawn.Contracts.csproj"));
        Write("Server/Modules/Bot/Bot.cs", "using Runepawn.Contracts.Game;\nnamespace Runepawn.Server.Bot;");

        Assert.Empty(ModuleRules.FindViolations(_root));
    }

    [Theory]
    [InlineData("../GameRules/Runepawn.Server.GameRules.csproj")]
    [InlineData(@"..\..\Host\Runepawn.Server.Host.csproj")]
    public void Reference_to_another_project_is_a_violation(string path)
    {
        Write("Server/Modules/Bot/Runepawn.Server.Bot.csproj", Reference(path));

        Assert.Single(ModuleRules.FindViolations(_root));
    }

    [Theory]
    [InlineData("using Runepawn.Client.Menu;")]
    [InlineData("var app = new Runepawn.Client.App.Root();")]
    [InlineData("using Runepawn.Server.MatchView;")]
    public void Use_of_another_module_in_code_is_a_violation(string code)
    {
        Write("Client/Modules/MatchView/MatchView.cs", code);

        Assert.Single(ModuleRules.FindViolations(_root));
    }

    [Fact]
    public void Client_modules_may_use_the_shared_components()
    {
        Write("Client/Modules/ShopView/ShopView.cs", "using Runepawn.Client.Ui;\nnamespace Runepawn.Client.ShopView;");

        Assert.Empty(ModuleRules.FindViolations(_root));
    }

    [Theory]
    [InlineData("Client/Ui/Window.cs", "using Runepawn.Client.ShopView;")]
    [InlineData("Client/Ui/Window.cs", "using Runepawn.Client.App;")]
    [InlineData("Server/Modules/Bot/Bot.cs", "using Runepawn.Client.Ui;")]
    public void Shared_components_know_no_module_and_are_only_for_the_client(string file, string code)
    {
        Write(file, code);

        Assert.Single(ModuleRules.FindViolations(_root));
    }

    [Fact]
    public void Contracts_depend_on_nothing()
    {
        Write("Shared/Contracts/Runepawn.Contracts.csproj",
            """<Project><ItemGroup><PackageReference Include="X" /><ProjectReference Include="../Y/Y.csproj" /></ItemGroup></Project>""");

        Assert.Equal(2, ModuleRules.FindViolations(_root).Count);
    }

    private static string Reference(string path) =>
        $"""<Project><ItemGroup><ProjectReference Include="{path}" /></ItemGroup></Project>""";

    private void Write(string path, string content)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }
}
