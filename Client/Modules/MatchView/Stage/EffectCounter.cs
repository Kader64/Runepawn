using Godot;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>
/// One row above a pawn: the icon and the turns of the most urgent effect, then small icons of the others.
/// It is never wider than a tile, so pawns next to each other do not cover it.
/// </summary>
internal sealed partial class EffectCounter : Node3D
{
    private const float MaxWidth = 0.98f;
    private const float IconSize = 0.46f;
    private const float SmallIconSize = 0.27f;
    private const float Gap = 0.02f;

    private static readonly StatusEffectId[] EffectsOnPawns =
        [StatusEffects.Stunned, StatusEffects.Shield, StatusEffects.Rage, StatusEffects.Poison, StatusEffects.Burning];

    private readonly Label3D _turns = PawnPiece.Number(Vector3.Zero);
    private readonly List<Sprite3D> _icons = [];

    public EffectCounter()
    {
        AddChild(_turns);
    }

    /// <summary>Icons from the left. The first one belongs to the number.</summary>
    public IReadOnlyList<StatusEffectId> Shown { get; private set; } = [];

    public string Text => _turns.Text;

    /// <summary>Width in tiles.</summary>
    public float Width { get; private set; }

    public void Show(IReadOnlyDictionary<StatusEffectId, int> effects)
    {
        Visible = effects.Count > 0;
        // The same order every time, also for effects that end together.
        StatusEffectId[] order = [.. effects.OrderBy(effect => effect.Value).ThenBy(effect => effect.Key.Value, StringComparer.Ordinal).Select(effect => effect.Key)];
        foreach (var icon in _icons)
        {
            RemoveChild(icon);
            icon.QueueFree();
        }
        _icons.Clear();
        Shown = order;
        if (order is not [var urgent, .. var others]) return;

        _turns.Visible = true;
        _turns.Text = effects[urgent].ToString();
        _turns.Modulate = Palette.Effect(urgent);
        // A label in 3D takes its font from the theme of the project.
        var font = ThemeDB.GetProjectTheme()?.DefaultFont ?? ThemeDB.FallbackFont;
        var numberWidth = (font.GetStringSize(_turns.Text, fontSize: _turns.FontSize).X + _turns.OutlineSize / 2f) * _turns.PixelSize;

        var full = IconSize + Gap + numberWidth + others.Length * (Gap + SmallIconSize);
        Width = Mathf.Min(full, MaxWidth);
        Scale = Vector3.One * (Width / full);

        var left = -full / 2;
        AddIcon(urgent, IconSize);
        _turns.Position = new Vector3(left + numberWidth / 2, 0, 0);
        left += numberWidth + Gap;
        foreach (var effect in others) AddIcon(effect, SmallIconSize);

        void AddIcon(StatusEffectId effect, float size)
        {
            var icon = Icon(effect, size);
            icon.Position = new Vector3(left + size / 2, 0, 0);
            left += size + Gap;
            _icons.Add(icon);
            AddChild(icon);
        }
    }

    /// <summary>For <see cref="EffectLibrary.WarmUp"/>. All digits and icons, so that their pictures are ready too.</summary>
    public static Node3D CreateSample()
    {
        var sample = new Node3D();
        var digits = PawnPiece.Number(Vector3.Zero);
        (digits.Text, digits.Visible) = ("0123456789", true);
        sample.AddChild(digits);
        foreach (var effect in EffectsOnPawns) sample.AddChild(Icon(effect, IconSize));
        return sample;
    }

    private static Sprite3D Icon(StatusEffectId effect, float size)
    {
        var texture = Look.Ui(UiNames.Effect(effect));
        return new Sprite3D
        {
            Texture = texture,
            PixelSize = size / texture.GetHeight(),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            Shaded = false,
            RenderPriority = PawnPiece.NumberPriority,
            TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
        };
    }
}
