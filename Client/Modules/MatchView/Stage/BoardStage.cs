using Godot;
using Runepawn.Client.MatchView.Logic;
using Runepawn.Client.Ui;
using Runepawn.Contracts.Assets;
using Runepawn.Contracts.Common;
using Runepawn.Contracts.Game;

namespace Runepawn.Client.MatchView.Stage;

/// <summary>The 3D board with pawns, die, marks and effects.</summary>
internal sealed partial class BoardStage : Node3D, IMatchStage
{
    private const int BackgroundLayer = -10;
    private const float HorizontalFov = 0.34f;
    private const float NearPlane = 1;
    /// <summary>Size of a pawn that has vanished. Zero has no inverse, which the engine reports as an error.</summary>
    private const float Hidden = 0.01f;
    /// <summary>Under the tiles, in view of the camera.</summary>
    private static readonly Vector3 InsideBoard = new(0, -0.2f, 0);
    private const float HopHeight = 0.45f;
    /// <summary>How far from a pawn a tap still counts, in tiles.</summary>
    private const float TouchRadius = 0.8f;

    private readonly Timeline _timeline;
    private readonly Dictionary<PawnRef, PawnPiece> _pawns = [];
    private readonly Dictionary<(PawnZone Zone, PawnRef Pawn), Vector3> _slots = [];
    private readonly BoardMarks _marks = new();
    private readonly EffectLibrary _effects = new();
    private readonly Node3D _dice = new() { Visible = false };
    private readonly Node3D _diceModel = ModelLibrary.CreateDice();
    private readonly Camera3D _camera = new() { Near = NearPlane, Far = 150 };

    private BoardLayout _layout = new(0, Board.MinPlayers);
    private Vector2 _viewport = Vector2.One;
    /// <summary>The last effect on a pawn. It is repeated where a pawn lands after a jump.</summary>
    private string? _jump;
    private int? _viewerSeat;
    private int _players;
    private IReadOnlyList<PawnLocation> _destinations = [];

    public BoardStage(Timeline timeline) => _timeline = timeline;

    /// <summary>The models and effects of the match have been drawn once, so nothing stops the game any more.</summary>
    public bool IsPrepared => _effects.IsWarm;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                // Shows the 2D picture that lies under everything.
                BackgroundMode = Godot.Environment.BGMode.Canvas,
                BackgroundCanvasMaxLayer = BackgroundLayer,
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Palette.AmbientLight,
                AmbientLightEnergy = 0.55f,
                TonemapMode = Godot.Environment.ToneMapper.Linear,
            },
        });
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-55, 35, 0),
            LightColor = Palette.Sun,
            LightEnergy = 0.85f,
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            DirectionalShadowMaxDistance = 70,
        });
        var background = new CanvasLayer { Layer = BackgroundLayer };
        AddChild(background);
        var picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(AssetFolders.Ui + UiNames.BackgroundMatch),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        background.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_camera);
        AddChild(_marks);
        AddChild(_effects);

        _dice.AddChild(_diceModel);
        AddChild(_dice);
    }

    /// <summary>Fits the board between two screen heights given in viewport pixels.</summary>
    public void Frame(Vector2 viewport, float top, float bottom)
    {
        if (viewport.X <= 0 || bottom - top < 100) return;
        _viewport = viewport;
        _camera.Transform = CameraFraming.Fit(HorizontalFov, viewport.Y / viewport.X, top / viewport.Y, bottom / viewport.Y);
    }

    /// <summary>
    /// Shows only a part of the same picture, as if it was enlarged. The camera does not move, so the perspective stays the same.
    /// </summary>
    public void Look(BoardZoom zoom)
    {
        var center = (_viewport / 2 - zoom.Offset) / zoom.Scale;
        var width = 2 * NearPlane * Mathf.Tan(HorizontalFov / 2);
        var offset = (center - _viewport / 2) * width / Mathf.Max(_viewport.X, 1);

        // The size is the height of the picture. With KeepAspect = Width the engine draws a frustum correctly, but
        // UnprojectPosition still takes the width for the height, so touches would miss the pawns.
        var height = width * _viewport.Y / Mathf.Max(_viewport.X, 1);
        _camera.SetFrustum(Mathf.Max(height, 0.001f) / zoom.Scale, new Vector2(offset.X, -offset.Y), NearPlane, _camera.Far);
    }

    public PawnRef? PawnAt(Vector2 screen) => _pawns.Values
        .Select(piece => (piece, distance: ScreenDistance(screen, piece.TouchPoint)))
        .Where(x => x.distance < TouchRadius)
        // Pawns in home are done, so they must not catch a tap meant for a pawn next to them.
        .OrderBy(x => x.piece.Location.Zone == PawnZone.Home)
        .ThenBy(x => x.distance)
        .Select(x => (PawnRef?)x.piece.Pawn)
        .FirstOrDefault();

    /// <summary>The highlighted destination under the finger.</summary>
    public PawnLocation? DestinationAt(Vector2 screen, int seat) => _destinations
        .Select(location => (location, distance: ScreenDistance(screen, PositionOf(new PawnRef(seat, 0), location))))
        .Where(x => x.distance < TouchRadius)
        .OrderBy(x => x.distance)
        .Select(x => (PawnLocation?)x.location)
        .FirstOrDefault();

    public void ShowMarks(TurnInput input)
    {
        _marks.Clear();
        foreach (var pawn in input.MovablePawns) Ring(pawn, input.IsOrdering ? Palette.Use : MoveColor(pawn));
        foreach (var pawn in input.UsablePawns) Ring(pawn, Palette.Use);
        foreach (var pawn in input.Targets) Ring(pawn, Palette.Target);
        if (input.Selected is { } selected && !input.MovablePawns.Contains(selected) && !input.UsablePawns.Contains(selected)) Ring(selected, UiColors.Cream);

        var moves = input.VisibleMoves.Where(m => m.Destination is not null).ToList();
        _destinations = [.. moves.Select(m => m.Destination!.Value).Distinct()];
        foreach (var move in moves)
        {
            if (move.Action is MovePawn { Pawn: var pawn })
            {
                // A disc would hide what lies on the tile, e.g. a fire that captures the pawn.
                var to = move.Destination!.Value;
                if (to.Zone == PawnZone.Track && _marks.Objects.Contains(to.Index)) _marks.AddRing(PositionOf(pawn, to), MoveColor(pawn));
                else _marks.AddDisc(PositionOf(pawn, to), MoveColor(pawn));
            }
            foreach (var captured in move.Captures) Ring(captured, Palette.Target);
        }

        Color MoveColor(PawnRef pawn) => input.IsLeaving(pawn) ? Palette.Leave : Palette.Move;

        void Ring(PawnRef pawn, Color color)
        {
            if (_pawns.TryGetValue(pawn, out var piece)) _marks.AddRing(piece.Position, color);
        }
    }

    public void ShowState(GameView view)
    {
        BuildFor(view);

        foreach (var state in view.Seats.SelectMany(s => s.Pawns))
        {
            var piece = _pawns[state.Pawn];
            Put(piece, state.Location);
            piece.ShowEffects(state.Effects);
            piece.MaxStacks = state.MaxStacks;
            piece.SetStacks(state.Stacks);
        }

        var objects = BoardObject.In(view).ToList();
        foreach (var index in _marks.Objects.Except(objects.Select(thing => thing.TrackIndex))) RemoveObject(index);
        foreach (var (kind, index, owner) in objects) PutObject(kind, index, owner);

        if (view.ActiveSeat == view.ViewerSeat) _dice.Visible = false;
        else PlaceDice(view.ActiveSeat, view.Roll ?? DiceValue);
    }

    public async Task RollDiceAsync(int seat, int value, bool isSure, CancellationToken cancellation)
    {
        var tray = _layout.DiceTray(seat);
        PlaceDice(seat, DiceValue);
        PlayDiceEffects(tray, isSure);
        var shown = _dice.Quaternion;
        // Away from the middle of the board.
        await _timeline.PlayAsync(DieMotion.OnBoard.Seconds, t =>
        {
            var (turn, place) = DieMotion.OnBoard.Throw(t * DieMotion.OnBoard.Seconds, value, shown, tray);
            (_dice.Quaternion, _dice.Position) = (turn.Normalized(), tray + place * _layout.DiceSize);
        }, cancellation);
        await _timeline.WaitAsync(MatchTuning.DiceRestSeconds, cancellation);
    }

    /// <summary>The viewer's die is a part of the panels, but it sounds the same.</summary>
    public void PlayDiceSound(bool isSure)
    {
        _effects.PlaySound(EffectNames.DiceRoll);
        if (isSure) _effects.PlaySound(EffectNames.DiceLucky);
    }

    private void PlayDiceEffects(Vector3 place, bool isSure)
    {
        _effects.Play(EffectNames.DiceRoll, place, UiColors.Cream);
        if (isSure) _effects.Play(EffectNames.DiceLucky, place, Palette.Gold);
    }

    public async Task MovePawnAsync(PawnRef pawn, PawnLocation from, PawnLocation to, CancellationToken cancellation)
    {
        var piece = _pawns[pawn];
        foreach (var location in _layout.Path(pawn.Seat, from, to))
        {
            var (start, end) = (piece.Position, PositionOf(pawn, location));
            piece.Face(end - start);
            await HopAsync(piece, start, end, HopHeight, MatchTuning.StepSeconds, cancellation, BoardLayout.PawnScale(location));
            _effects.Play(EffectNames.PawnMove, end, UiColors.Cream with { A = 0.6f });
        }
        Put(piece, to);
    }

    public async Task LeaveBaseAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation)
    {
        var piece = _pawns[pawn];
        var target = PositionOf(pawn, to);
        _effects.Play(EffectNames.PawnLeaveBase, target, Palette.Gold);
        await HopAsync(piece, piece.Position, target, 2, MatchTuning.LeaveBaseMoment, cancellation);
        Put(piece, to);
    }

    public async Task TeleportAsync(IReadOnlyList<(PawnRef Pawn, PawnLocation To)> pawns, CancellationToken cancellation)
    {
        var pieces = pawns.Select(p => _pawns[p.Pawn]).ToList();
        await ScaleAsync(pieces, 1, Hidden, MatchTuning.VanishSeconds, cancellation);
        foreach (var (pawn, to) in pawns) Put(_pawns[pawn], to, Hidden);
        // In a swap both places have already had the effect.
        if (pieces is [var single] && _jump is { } effect)
            _effects.Play(effect, single.Position, Palette.Magic, withSound: false);
        await ScaleAsync(pieces, Hidden, 1, MatchTuning.AppearSeconds, cancellation);
    }

    public async Task CaptureAsync(PawnRef pawn, CancellationToken cancellation)
    {
        var piece = _pawns[pawn];
        _effects.Play(EffectNames.PawnCapture, piece.Position, Palette.Target);
        piece.ClearEffects();
        piece.SetStacks(0);
        await ScaleAsync([piece], 1, Hidden, MatchTuning.CaptureMoment, cancellation);
        await _timeline.WaitAsync(MatchTuning.EffectSeconds, cancellation);
        Put(piece, new PawnLocation(PawnZone.StartBase, 0), Hidden);
        await ScaleAsync([piece], Hidden, 1, MatchTuning.AppearSeconds, cancellation);
    }

    public async Task RebornAsync(PawnRef pawn, PawnLocation to, CancellationToken cancellation)
    {
        var piece = _pawns[pawn];
        var name = EffectNames.Ability(Abilities.Rebirth);
        _effects.Play(name, PositionOf(pawn, to), Palette.Gold);
        await ScaleAsync([piece], 1, Hidden, MatchTuning.VanishSeconds, cancellation);
        Put(piece, to, Hidden);
        await _timeline.WaitAsync(Math.Max(0, _effects.Describe(name).Moment - MatchTuning.VanishSeconds), cancellation);
        await ScaleAsync([piece], Hidden, 1, MatchTuning.AppearSeconds, cancellation);
    }

    public Task ReachHomeAsync(PawnRef pawn, CancellationToken cancellation)
    {
        var piece = _pawns[pawn];
        Put(piece, new PawnLocation(PawnZone.Home, 0));
        _effects.Play(EffectNames.PawnEnterHome, piece.Position, Palette.Gold);
        return HopAsync(piece, piece.Position, piece.Position, 1.2f, MatchTuning.EnterHomeMoment, cancellation, BoardLayout.HomeScale);
    }

    public Task UseAbilityAsync(PawnRef pawn, AbilityId ability, PawnRef? target, CancellationToken cancellation) =>
        ShowOnPawnsAsync(EffectNames.Ability(ability), pawn, target, cancellation);

    public Task UseCommanderAsync(int seat, CommanderId commander, PawnRef? pawn, PawnRef? target, CancellationToken cancellation)
    {
        var name = EffectNames.Commander(commander);
        if (pawn is { } ordered) return ShowOnPawnsAsync(name, ordered, target, cancellation);
        // Before the first roll of a turn the die still lies at the previous player.
        if (seat != _viewerSeat) PlaceDice(seat, DiceValue);
        _effects.Play(name, _layout.DiceTray(seat), Palette.Magic);
        return _timeline.WaitAsync(_effects.Describe(name).Moment, cancellation);
    }

    private Task ShowOnPawnsAsync(string name, PawnRef pawn, PawnRef? target, CancellationToken cancellation)
    {
        _jump = name;
        var (moment, place) = _effects.Describe(name);
        PawnRef[] pawns = target is not { } other || place == EffectPlace.Pawn ? [pawn]
            : place == EffectPlace.Target ? [other]
            : [pawn, other];
        foreach (var at in pawns) _effects.Play(name, _pawns[at].Position, Palette.Magic, withSound: at == pawns[0]);
        // The result follows at the key moment, after a jumping pawn has vanished.
        return _timeline.WaitAsync(Math.Max(0, moment - MatchTuning.VanishSeconds), cancellation);
    }

    public void SetStacks(PawnRef pawn, int stacks) => _pawns[pawn].SetStacks(stacks);

    public void SetEffect(PawnRef pawn, StatusEffectId effect, int? turnsLeft) =>
        _pawns[pawn].SetEffect(effect, turnsLeft);

    public void RemoveEffect(PawnRef pawn, StatusEffectId effect) => _pawns[pawn].RemoveEffect(effect);

    public void PutObject(BoardObjectKind kind, int trackIndex, int ownerSeat) =>
        _marks.PutObject(kind, trackIndex, TrackPosition(trackIndex), ColorOf(ownerSeat));

    public void RemoveObject(int trackIndex) => _marks.RemoveObject(trackIndex);

    public async Task UseObjectAsync(int trackIndex, CancellationToken cancellation)
    {
        await _timeline.WaitAsync(MatchTuning.ObjectSeconds, cancellation);
        RemoveObject(trackIndex);
    }

    public Task WaitAsync(double seconds, CancellationToken cancellation) => _timeline.WaitAsync(seconds, cancellation);

    public void SetSpeed(float speed) => _timeline.Speed = speed;

    public PawnPiece Piece(PawnRef pawn) => _pawns[pawn];

    /// <summary>Where a finger would touch the pawn, in viewport pixels.</summary>
    public Vector2 ScreenPosition(PawnRef pawn) => _camera.UnprojectPosition(_pawns[pawn].TouchPoint);

    /// <summary>The value on top of the die.</summary>
    public int DiceValue => DiceFaces.Top(_dice.Quaternion);

    /// <summary>Creates the models on the first state. The pawns of a match never change.</summary>
    private void BuildFor(GameView view)
    {
        if (_viewerSeat == view.ViewerSeat) return;
        if (_viewerSeat is not null) throw new InvalidOperationException("The viewer's seat cannot change during a match.");
        _viewerSeat = view.ViewerSeat;
        _layout = new BoardLayout(view.ViewerSeat, view.Seats.Count);
        _diceModel.Scale = Vector3.One * _layout.DiceSize;
        _players = view.Seats.Count;

        AddChild(ModelLibrary.CreateBoard());
        var sides = view.Seats.ToDictionary(s => _layout.QuartersTo(s.Seat), s => s.Seat);
        for (var quarter = 0; quarter < 4; quarter++)
        {
            int? seat = sides.TryGetValue(quarter, out var player) ? player : null;
            var side = ModelLibrary.CreateSide(seat is { } s ? Palette.Side(s, view.ViewerSeat, _players) : ModelNames.Grove, quarter);
            AddChild(side);
            if (seat is not null) ReadSlots(side, seat.Value);
        }

        foreach (var state in view.Seats.SelectMany(s => s.Pawns))
        {
            var piece = new PawnPiece(state.Pawn, state.Type, ColorOf(state.Pawn.Seat));
            _pawns[state.Pawn] = piece;
            AddChild(piece);
        }

        _effects.WarmUp(InsideBoard,
            () => ModelLibrary.CreateObject(BoardObjectKind.Trap, UiColors.Cream), () => ModelLibrary.CreateObject(BoardObjectKind.Rune, UiColors.Cream),
            () => ModelLibrary.CreateObject(BoardObjectKind.Fire, UiColors.Cream),
            EffectCounter.CreateSample, _marks.CreateSampleRing, _marks.CreateSampleDisc);
    }

    private Color ColorOf(int seat) => Palette.Player(seat, _viewerSeat ?? 0, _players);

    /// <summary>The model of a side says where its pedestals are. Without them the layout is used.</summary>
    private void ReadSlots(Node3D side, int seat)
    {
        foreach (var zone in new[] { PawnZone.StartBase, PawnZone.Home })
            for (var slot = 0; slot < Board.PawnsPerPlayer; slot++)
                if (side.FindChild($"{zone}_{slot}", owned: false) is Node3D place)
                    _slots[(zone, new PawnRef(seat, slot))] = ToLocal(place.GlobalPosition);
    }

    private Vector3 PositionOf(PawnRef pawn, PawnLocation location) =>
        _slots.TryGetValue((location.Zone, pawn), out var slot) ? slot : _layout.Position(pawn, location);

    private Vector3 TrackPosition(int index) => _layout.Position(default, new PawnLocation(PawnZone.Track, index));

    private void Put(PawnPiece piece, PawnLocation location, float? scale = null)
    {
        piece.Location = location;
        piece.Position = PositionOf(piece.Pawn, location);
        piece.Scale = Vector3.One * (scale ?? BoardLayout.PawnScale(location));
        piece.FacePlayer();
    }

    private Task HopAsync(PawnPiece piece, Vector3 from, Vector3 to, float height, double seconds, CancellationToken cancellation, float scale = 1)
    {
        var startScale = piece.Scale.X;
        return _timeline.PlayAsync(seconds, t =>
        {
            piece.Position = from.Lerp(to, t) + Vector3.Up * (4 * height * t * (1 - t));
            piece.Scale = Vector3.One * Mathf.Lerp(startScale, scale, t);
        }, cancellation);
    }

    private Task ScaleAsync(IReadOnlyList<PawnPiece> pieces, float from, float to, double seconds, CancellationToken cancellation) =>
        _timeline.PlayAsync(seconds, t =>
        {
            foreach (var piece in pieces) piece.Scale = Vector3.One * Mathf.Lerp(from, to, t);
        }, cancellation);

    private void PlaceDice(int seat, int value)
    {
        _dice.Visible = true;
        _dice.Position = _layout.DiceTray(seat) + Vector3.Up * (_layout.DiceSize / 2);
        _dice.Quaternion = DieMotion.OnBoard.Rest(value);
    }

    /// <summary>Distance on the screen in units of a tile at that place.</summary>
    private float ScreenDistance(Vector2 screen, Vector3 world)
    {
        var center = _camera.UnprojectPosition(world);
        var tile = _camera.UnprojectPosition(world + Vector3.Right).DistanceTo(center);
        return screen.DistanceTo(center) / Mathf.Max(tile, 1);
    }
}
