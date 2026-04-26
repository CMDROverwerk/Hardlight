// SPDX-FileCopyrightText: 2025 Ark
// SPDX-FileCopyrightText: 2025 RikuTheKiller
// SPDX-FileCopyrightText: 2025 ark1368
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Client.Shuttles.UI;
using Content.Shared._Mono.FireControl;
using Content.Shared.Physics;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Content.Client._Mono.Radar;
using Content.Shared._Mono.Radar;
using Content.Shared._Crescent.ShipShields;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.Physics.Collision.Shapes;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Client._Mono.FireControl.UI;

public sealed class FireControlNavControl : BaseShuttleControl
{
    [Dependency] private readonly IMapManager _mapManager = default!;
    private readonly SharedShuttleSystem _shuttles;
    private readonly SharedTransformSystem _transform;
    private readonly RadarBlipsSystem _blips;
    private readonly SharedPhysicsSystem _physics;

    private EntityCoordinates? _coordinates;
    private EntityUid? _consoleEntity;
    private Angle? _rotation;
    private Dictionary<NetEntity, List<DockingPortState>> _docks = new();

    private EntityUid? _activeConsole;
    private FireControllableEntry[]? _controllables;
    private HashSet<NetEntity> _selectedWeapons = new();

    private List<Entity<MapGridComponent>> _grids = new();

    #region Mono

    private static readonly float RadarRequestInterval = (float) RadarBlipsSystem.RequestThrottle.TotalSeconds;
    private float _requestAccumulator = 0f;
    #endregion

    private bool _isMouseDown;
    private bool _isMouseInside;
    private Vector2 _lastMousePos;
    private float _lastFireTime;
    private const float FireRateLimit = 0.1f;
    private float _lastCursorUpdateTime;
    private const float CursorUpdateInterval = 0.05f;

    // Lock-on state. A locked target is either a single tagged radar blip
    // (entity-level lock, e.g. an individual cannon / thruster / generator if
    // it carries a RadarBlipComponent) or a whole enemy grid.
    private NetEntity? _lockedBlip;
    private EntityUid? _lockedGrid;
    // Hit-test radius (pixels) when right-clicking a blip on the radar.
    private const float LockHitRadiusPx = 14f;
    // Cap for the world-space hit radius so a far zoom-out doesn't grab
    // distant blips the player didn't visually click on.
    private const float LockHitRadiusWorldMax = 8f;

    public Action<EntityCoordinates>? OnRadarClick;
    public Action? OnLockChanged;
    public bool ShowIFF { get; set; } = true;
    public bool RotateWithEntity { get; set; } = true;

    public FireControlNavControl() : base(64f, 1500f, 512f)
    {
        IoCManager.InjectDependencies(this);
        _shuttles = EntManager.System<SharedShuttleSystem>();
        _transform = EntManager.System<SharedTransformSystem>();
        _blips = EntManager.System<RadarBlipsSystem>();
        _physics = EntManager.System<SharedPhysicsSystem>();

        OnMouseEntered += HandleMouseEntered;
        OnMouseExited += HandleMouseExited;
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        if (_isMouseInside)
        {
            _lastMousePos = args.RelativePosition;

            // Continuously update the cursor position for guided missiles
            TryUpdateCursorPosition(_lastMousePos);
        }
    }

    private void HandleMouseEntered(GUIMouseHoverEventArgs args)
    {
        _isMouseInside = true;
        _lastMousePos = UserInterfaceManager.MousePositionScaled.Position - GlobalPosition;
    }

    private void HandleMouseExited(GUIMouseHoverEventArgs args)
    {
        _isMouseInside = false;
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function == EngineKeyFunctions.UIRightClick)
        {
            // Only intercept the click if we're actually wired up to a console;
            // otherwise let it propagate (e.g. for a context menu elsewhere).
            if (_consoleEntity == null || _coordinates == null || _rotation == null)
                return;

            TryToggleLockAtPosition(args.RelativePosition);
            args.Handle();
            return;
        }

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _isMouseDown = true;
        _lastMousePos = args.RelativePosition;
        TryFireAtPosition(_lastMousePos);
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _isMouseDown = false;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        _requestAccumulator += args.DeltaSeconds;

        if (_requestAccumulator >= RadarRequestInterval)
        {
            _requestAccumulator = 0;

            if (_consoleEntity != null)
                _blips.RequestBlips((EntityUid)_consoleEntity);
        }

        if (_isMouseDown && _isMouseInside)
        {
            var currentTime = IoCManager.Resolve<IGameTiming>().CurTime.TotalSeconds;
            if (currentTime - _lastFireTime >= FireRateLimit)
            {
                var mousePos = UserInterfaceManager.MousePositionScaled.Position - GlobalPosition;
                if (mousePos != _lastMousePos)
                {
                    _lastMousePos = mousePos;
                }
                TryFireAtPosition(_lastMousePos);
                _lastFireTime = (float)currentTime;
            }
        }
    }

    private void TryFireAtPosition(Vector2 relativePosition)
    {
        if (_coordinates == null || _rotation == null || OnRadarClick == null)
            return;

        var a = InverseScalePosition(relativePosition);
        var relativeWorldPos = new Vector2(a.X, -a.Y);
        relativeWorldPos = _rotation.Value.RotateVec(relativeWorldPos);
        var coords = _coordinates.Value.Offset(relativeWorldPos);
        OnRadarClick?.Invoke(coords);
    }

    /// <summary>
    /// Convert a UI-relative mouse position to map coordinates using the
    /// same transform as <see cref="TryFireAtPosition"/>.
    /// </summary>
    private MapCoordinates? RelativeToMapCoords(Vector2 relativePosition)
    {
        if (_coordinates == null || _rotation == null)
            return null;

        var a = InverseScalePosition(relativePosition);
        var relativeWorldPos = new Vector2(a.X, -a.Y);
        relativeWorldPos = _rotation.Value.RotateVec(relativeWorldPos);
        var coords = _coordinates.Value.Offset(relativeWorldPos);
        return _transform.ToMapCoordinates(coords);
    }

    /// <summary>
    /// Right-click handler. Tries to lock onto whatever's under the cursor
    /// (preferring a tagged radar blip, then an enemy grid). Right-clicking
    /// empty space clears any existing lock.
    /// </summary>
    private void TryToggleLockAtPosition(Vector2 relativePosition)
    {
        var clickMap = RelativeToMapCoords(relativePosition);
        if (clickMap == null)
            return;

        // Resolve our own grid up-front so we can exclude self from both passes.
        var ourGrid = _coordinates?.EntityId is { } ent && EntManager.TryGetComponent<TransformComponent>(ent, out var ourXform)
            ? ourXform.GridUid
            : null;

        // Use the world-space hit radius derived from the on-screen radius,
        // clamped so far-zoom right-clicks stay "near the cursor".
        var worldHitRadius = Math.Min(LockHitRadiusPx / Math.Max(MinimapScale, 0.0001f), LockHitRadiusWorldMax);
        var worldHitRadiusSq = worldHitRadius * worldHitRadius;

        // 1) Closest tagged blip within hit radius (excluding our own grid).
        NetEntity? bestBlip = null;
        var bestDistSq = worldHitRadiusSq;
        foreach (var blip in _blips.GetCurrentBlips())
        {
            if (ourGrid != null && blip.GridUid == ourGrid)
                continue;
            var blipMap = _transform.ToMapCoordinates(blip.Position);
            if (blipMap.MapId != clickMap.Value.MapId)
                continue;
            var dSq = Vector2.DistanceSquared(blipMap.Position, clickMap.Value.Position);
            if (dSq < bestDistSq)
            {
                bestDistSq = dSq;
                bestBlip = blip.NetUid;
            }
        }

        if (bestBlip != null)
        {
            SetLock(bestBlip, null);
            return;
        }

        // 2) Otherwise try an enemy grid under the cursor.
        var grids = new List<Entity<MapGridComponent>>();
        var pad = new Vector2(0.5f, 0.5f);
        _mapManager.FindGridsIntersecting(clickMap.Value.MapId, new Box2(clickMap.Value.Position - pad, clickMap.Value.Position + pad), ref grids, approx: true, includeMap: false);
        foreach (var grid in grids)
        {
            if (grid.Owner == ourGrid)
                continue;
            SetLock(null, grid.Owner);
            return;
        }

        // 3) Empty space -> clear lock.
        ClearLock();
    }

    private void SetLock(NetEntity? blip, EntityUid? grid)
    {
        if (_lockedBlip == blip && _lockedGrid == grid)
            return;

        _lockedBlip = blip;
        _lockedGrid = grid;
        OnLockChanged?.Invoke();
    }

    /// <summary>
    /// Currently locked target (blip uid, or null if grid/none).
    /// </summary>
    public NetEntity? LockedBlip => _lockedBlip;

    /// <summary>
    /// Currently locked grid (or null if blip/none).
    /// </summary>
    public EntityUid? LockedGrid => _lockedGrid;

    public void ClearLock()
    {
        SetLock(null, null);
    }

    public void SetMatrix(EntityCoordinates? coordinates, Angle? angle)
    {
        _coordinates = coordinates;
        _rotation = angle;
    }

    public void SetConsole(EntityUid? consoleEntity)
    {
        if (_consoleEntity == consoleEntity)
            return;

        _consoleEntity = consoleEntity;
        ClearLock();
        _requestAccumulator = 0f;

        if (_consoleEntity != null)
            _blips.RequestBlips(_consoleEntity.Value, force: true);
    }

    public void UpdateState(NavInterfaceState state)
    {
        SetMatrix(EntManager.GetCoordinates(state.Coordinates), state.Angle);
        _docks = state.Docks;
        RotateWithEntity = state.RotateWithEntity;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        DrawBacking(handle);
        DrawCircles(handle);

        if (_coordinates == null || _rotation == null)
        {
            DrawNoSignal(handle);
            return;
        }

        var xformQuery = EntManager.GetEntityQuery<TransformComponent>();
        var fixturesQuery = EntManager.GetEntityQuery<FixturesComponent>();
        var bodyQuery = EntManager.GetEntityQuery<PhysicsComponent>();

        if (!xformQuery.TryGetComponent(_coordinates.Value.EntityId, out var xform)
            || xform.MapID == MapId.Nullspace)
        {
            return;
        }

        var mapPos = _transform.ToMapCoordinates(_coordinates.Value);
        var posMatrix = Matrix3Helpers.CreateTransform(_coordinates.Value.Position, _rotation.Value);
        var ourEntRot = RotateWithEntity ? _transform.GetWorldRotation(xform) : _rotation.Value;
        var ourEntMatrix = Matrix3Helpers.CreateTransform(_transform.GetWorldPosition(xform), ourEntRot);
        var shuttleToWorld = Matrix3x2.Multiply(posMatrix, ourEntMatrix);
        Matrix3x2.Invert(shuttleToWorld, out var worldToShuttle);
        var shuttleToView = Matrix3x2.CreateScale(new Vector2(MinimapScale, -MinimapScale)) * Matrix3x2.CreateTranslation(MidPointVector);
        var worldToView = worldToShuttle * shuttleToView;
        Matrix3x2.Invert(worldToView, out var viewToWorld);

        var ourGridId = xform.GridUid;
        if (EntManager.TryGetComponent<MapGridComponent>(ourGridId, out var ourGrid) &&
            fixturesQuery.HasComponent(ourGridId.Value))
        {
            var ourGridToWorld = _transform.GetWorldMatrix(ourGridId.Value);
            var ourGridToShuttle = Matrix3x2.Multiply(ourGridToWorld, worldToShuttle);
            var ourGridToView = ourGridToShuttle * shuttleToView;
            var color = _shuttles.GetIFFColor(ourGridId.Value, self: true);

            DrawGrid(handle, ourGridToView, (ourGridId.Value, ourGrid), color);
        }

        const float radarVertRadius = 2f;
        var radarPosVerts = new Vector2[]
        {
            ScalePosition(new Vector2(0f, -radarVertRadius)),
            ScalePosition(new Vector2(radarVertRadius / 2f, 0f)),
            ScalePosition(new Vector2(0f, radarVertRadius)),
            ScalePosition(new Vector2(radarVertRadius / -2f, 0f)),
        };

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, radarPosVerts, Color.Lime);

        // Draw shields
        DrawShields(handle, xform, worldToShuttle);

        // Draw safe zone ring
        DrawSafeZoneRing(handle);

        _grids.Clear();
        var maxRange = new Vector2(WorldRange, WorldRange);
        _mapManager.FindGridsIntersecting(xform.MapID, new Box2(mapPos.Position - maxRange, mapPos.Position + maxRange), ref _grids, approx: true, includeMap: false);

        foreach (var grid in _grids)
        {
            var gUid = grid.Owner;
            if (gUid == ourGridId || !fixturesQuery.HasComponent(gUid))
                continue;

            var gridBody = bodyQuery.GetComponent(gUid);
            EntManager.TryGetComponent<IFFComponent>(gUid, out var iff);

            if (!_shuttles.CanDraw(gUid, gridBody, iff))
                continue;

            var curGridToWorld = _transform.GetWorldMatrix(gUid);
            var curGridToView = curGridToWorld * worldToView;

            var labelColor = _shuttles.GetIFFColor(grid, self: false, iff);
            var coordColor = new Color(labelColor.R * 0.8f, labelColor.G * 0.8f, labelColor.B * 0.8f, 0.5f);

            DrawGrid(handle, curGridToView, grid, labelColor);

            if (ShowIFF)
            {
                var labelName = _shuttles.GetIFFLabel(grid, self: false, iff);
                if (labelName != null)
                {
                    var gridBounds = grid.Comp.LocalAABB;
                    var gridCentre = Vector2.Transform(gridBody.LocalCenter, curGridToView);

                    var distance = gridCentre.Length();
                    var labelText = Loc.GetString("shuttle-console-iff-label", ("name", labelName),
                        ("distance", $"{distance:0.0}"));

                    var mapCoords = _transform.GetWorldPosition(gUid);
                    var coordsText = $"({mapCoords.X:0.0}, {mapCoords.Y:0.0})";

                    var labelDimensions = handle.GetDimensions(Font, labelText, 1f);
                    var coordsDimensions = handle.GetDimensions(Font, coordsText, 0.7f);

                    var yOffset = Math.Max(gridBounds.Height, gridBounds.Width) * MinimapScale / 1.8f;

                    var gridScaledPosition = gridCentre - new Vector2(0, -yOffset);

                    var gridOffset = gridScaledPosition / PixelSize - new Vector2(0.5f, 0.5f);
                    var offsetMax = Math.Max(Math.Abs(gridOffset.X), Math.Abs(gridOffset.Y)) * 2f;
                    if (offsetMax > 1)
                    {
                        gridOffset = new Vector2(gridOffset.X / offsetMax, gridOffset.Y / offsetMax);
                        gridScaledPosition = (gridOffset + new Vector2(0.5f, 0.5f)) * PixelSize;
                    }

                    var labelUiPosition = gridScaledPosition - new Vector2(labelDimensions.X / 2f, 0);
                    var coordUiPosition = gridScaledPosition - new Vector2(coordsDimensions.X / 2f, -labelDimensions.Y);

                    var controlExtents = PixelSize - new Vector2(labelDimensions.X, labelDimensions.Y);
                    labelUiPosition = Vector2.Clamp(labelUiPosition, Vector2.Zero, controlExtents);

                    handle.DrawString(Font, labelUiPosition, labelText, labelColor);

                    if (offsetMax < 1)
                    {
                        handle.DrawString(Font, coordUiPosition, coordsText, 0.7f, coordColor);
                    }
                }
            }
        }

        #region Mono

        foreach (var blipData in _blips.GetCurrentBlips())
        {
            var mapPosition = _transform.ToMapCoordinates(blipData.Position).Position;
            var viewPosition = Vector2.Transform(mapPosition, worldToView);
            var config = blipData.Config;
            var shape = config.Shape;
            var color = config.Color;
            var scale = (config.Bounds.Width + config.Bounds.Height) / 6f;

            if (shape == RadarBlipShape.Ring)
            {
                DrawShieldRing(handle, viewPosition, scale, color.WithAlpha(0.8f));
            }
            else
            {
                DrawBlipShape(handle, viewPosition, scale * 3f, color.WithAlpha(0.8f), shape);
            }

            if (_isMouseInside && _controllables != null)
            {
                var worldPosition = mapPosition;
                var isFireControllable = _controllables.Any(c =>
                {
                    var coords = EntManager.GetCoordinates(c.Coordinates);
                    var entityMapPos = _transform.ToMapCoordinates(coords);
                    return Vector2.Distance(entityMapPos.Position, worldPosition) < 0.1f &&
                           _selectedWeapons.Contains(c.NetEntity);
                });

                if (isFireControllable)
                {
                    var cursorViewPos = InverseScalePosition(_lastMousePos);
                    cursorViewPos = ScalePosition(cursorViewPos);

                    var cursorWorldPos = Vector2.Transform(cursorViewPos, viewToWorld);

                    var direction = cursorWorldPos - worldPosition;
                    var ray = new CollisionRay(worldPosition, direction.Normalized(), (int)CollisionGroup.Impassable);

                    var results = _physics.IntersectRay(xform.MapID, ray, direction.Length(), ignoredEnt: _coordinates?.EntityId);

                    if (!results.Any())
                    {
                        handle.DrawLine(viewPosition, cursorViewPos, color.WithAlpha(0.3f));
                    }
                }
            }
        }

        // Draw hitscan lines from the radar blips system
        var hitscanLines = _blips.GetRawHitscanLines();
        foreach (var line in hitscanLines)
        {
            Vector2 startPosInView;
            Vector2 endPosInView;

            // Handle differently based on if there's a grid
            if (line.Grid == null)
            {
                // For world-space lines without a grid, use standard world transformation
                startPosInView = Vector2.Transform(line.Start, worldToShuttle * shuttleToView);
                endPosInView = Vector2.Transform(line.End, worldToShuttle * shuttleToView);
            }
            else
            {
                // For grid-relative lines, we need to transform from grid space to world space first
                var gridEntity = EntManager.GetEntity(line.Grid.Value);
                if (EntManager.TryGetComponent<TransformComponent>(gridEntity, out var gridXform))
                {
                    var gridToWorld = _transform.GetWorldMatrix(gridEntity);
                    var gridStartWorld = Vector2.Transform(line.Start, gridToWorld);
                    var gridEndWorld = Vector2.Transform(line.End, gridToWorld);

                    startPosInView = Vector2.Transform(gridStartWorld, worldToShuttle * shuttleToView);
                    endPosInView = Vector2.Transform(gridEndWorld, worldToShuttle * shuttleToView);
                }
                else
                {
                    // Fallback to treating as world coordinates if grid transform is not available
                    startPosInView = Vector2.Transform(line.Start, worldToShuttle * shuttleToView);
                    endPosInView = Vector2.Transform(line.End, worldToShuttle * shuttleToView);
                }
            }

            // Check if the line is within the view bounds before drawing
            var viewBounds = new Box2(-3f, -3f, Size.X + 3f, Size.Y + 3f);
            var lineBounds = new Box2(
                Math.Min(startPosInView.X, endPosInView.X),
                Math.Min(startPosInView.Y, endPosInView.Y),
                Math.Max(startPosInView.X, endPosInView.X),
                Math.Max(startPosInView.Y, endPosInView.Y)
            );

            if (viewBounds.Intersects(lineBounds))
            {
                handle.DrawLine(startPosInView, endPosInView, line.Color.WithAlpha(0.8f));
            }
        }

        // Lock-on reticle + lead indicator (drawn last so it sits on top).
        DrawLockOn(handle, xform, worldToView);

        ClearShader(handle);
        #endregion
    }

    /// <summary>
    /// Draw a red diamond reticle around the locked target and a "shoot here"
    /// marker at the predicted lead intercept point, computed from the
    /// currently selected weapons' projectile speeds.
    /// </summary>
    private void DrawLockOn(DrawingHandleScreen handle, TransformComponent ourXform, Matrix3x2 worldToView)
    {
        if (_lockedBlip == null && _lockedGrid == null)
            return;

        // Resolve target world position, velocity, and bounding radius.
        Vector2 targetWorldPos;
        Vector2 targetVel;
        float targetWorldRadius;
        EntityUid? targetGrid = null;

        if (_lockedBlip is { } blipUid)
        {
            BlipData? found = null;
            foreach (var b in _blips.GetCurrentBlips())
            {
                if (b.NetUid == blipUid)
                {
                    found = b;
                    break;
                }
            }

            if (found == null)
            {
                ClearLock();
                return;
            }

            var blipMap = _transform.ToMapCoordinates(found.Value.Position);
            if (blipMap.MapId != ourXform.MapID)
            {
                ClearLock();
                return;
            }

            targetWorldPos = blipMap.Position;
            targetGrid = found.Value.GridUid;
            targetVel = targetGrid != null
                ? _physics.GetMapLinearVelocity(targetGrid.Value)
                : Vector2.Zero;
            // Tagged blips are usually point-like; pick a small reticle.
            var cfg = found.Value.Config;
            targetWorldRadius = MathF.Max(0.6f, (cfg.Bounds.Width + cfg.Bounds.Height) * 0.5f);
        }
        else
        {
            var gridUid = _lockedGrid!.Value;
            if (!EntManager.TryGetComponent<TransformComponent>(gridUid, out var gxform)
                || gxform.MapID != ourXform.MapID
                || !EntManager.TryGetComponent<MapGridComponent>(gridUid, out var gridComp))
            {
                // Target gone or out of map -> drop lock.
                ClearLock();
                return;
            }

            targetWorldPos = _transform.GetWorldPosition(gxform);
            targetVel = _physics.GetMapLinearVelocity(gridUid);
            targetGrid = gridUid;
            var aabb = gridComp.LocalAABB;
            targetWorldRadius = MathF.Max(aabb.Width, aabb.Height) * 0.5f;
        }

        var ourGridUid = ourXform.GridUid;
        var ourVel = ourGridUid != null
            ? _physics.GetMapLinearVelocity(ourGridUid.Value)
            : Vector2.Zero;

        var lockColor = Color.Red;
        var leadColor = new Color(1f, 0.45f, 0.1f);

        // Red diamond reticle around the target.
        var targetView = Vector2.Transform(targetWorldPos, worldToView);
        var reticlePx = MathF.Max(targetWorldRadius * MinimapScale + 6f, 14f);
        DrawDiamondOutline(handle, targetView, reticlePx, lockColor, 2f);

        // Compute average lead point across selected weapons.
        if (_controllables == null || _selectedWeapons.Count == 0)
            return;

        var sumIntercept = Vector2.Zero;
        var solved = 0;
        var gunQuery = EntManager.GetEntityQuery<GunComponent>();

        foreach (var ctrl in _controllables)
        {
            if (!_selectedWeapons.Contains(ctrl.NetEntity))
                continue;

            var gunEnt = EntManager.GetEntity(ctrl.NetEntity);
            if (!gunQuery.TryGetComponent(gunEnt, out var gun))
                continue;

            // Don't try to lead hitscan weapons; they hit instantly.
            if (EntManager.HasComponent<Content.Shared.Weapons.Hitscan.Components.HitscanBasicRaycastComponent>(gunEnt))
            {
                sumIntercept += targetWorldPos;
                solved++;
                continue;
            }

            var projSpeed = gun.ProjectileSpeedModified > 0f ? gun.ProjectileSpeedModified : gun.ProjectileSpeed;
            var gunCoords = EntManager.GetCoordinates(ctrl.Coordinates);
            var gunMap = _transform.ToMapCoordinates(gunCoords);
            if (gunMap.MapId != ourXform.MapID)
                continue;

            if (FireControlLeadSolver.TrySolve(gunMap.Position, targetWorldPos, targetVel, ourVel, projSpeed,
                    out var intercept, out _, out _))
            {
                sumIntercept += intercept;
                solved++;
            }
        }

        if (solved == 0)
            return;

        var avgIntercept = sumIntercept / solved;
        var leadView = Vector2.Transform(avgIntercept, worldToView);

        // Clip the lead indicator to the radar viewport so a far-future
        // intercept doesn't draw across (or way outside of) the control.
        var viewBox = new Box2(0f, 0f, Size.X, Size.Y);
        var leadInside = viewBox.Contains(leadView);
        var lineEnd = leadInside ? leadView : ClipSegmentToBox(targetView, leadView, viewBox);

        // Connect target -> lead point with a faint line.
        handle.DrawLine(targetView, lineEnd, leadColor.WithAlpha(0.5f));

        if (leadInside)
        {
            // Diamond marker + inner dot at the precise aim point.
            DrawDiamondOutline(handle, leadView, 8f, leadColor, 2f);
            handle.DrawCircle(leadView, 2f, leadColor);
        }
        else
        {
            // Off-screen: small arrow-style marker at the edge so the player
            // still has a directional cue toward where to aim.
            handle.DrawCircle(lineEnd, 3f, leadColor);
        }
    }

    /// <summary>
    /// Returns the point where the segment <paramref name="from"/> -> <paramref name="to"/>
    /// exits <paramref name="box"/>. Assumes <paramref name="from"/> is inside (or at worst on)
    /// the box; if not, returns <paramref name="to"/> clamped to the box.
    /// </summary>
    private static Vector2 ClipSegmentToBox(Vector2 from, Vector2 to, Box2 box)
    {
        var dir = to - from;
        if (dir.LengthSquared() < 1e-6f)
            return Vector2.Clamp(to, new Vector2(box.Left, box.Bottom), new Vector2(box.Right, box.Top));

        var tMax = 1f;
        if (dir.X > 0f)
            tMax = MathF.Min(tMax, (box.Right - from.X) / dir.X);
        else if (dir.X < 0f)
            tMax = MathF.Min(tMax, (box.Left - from.X) / dir.X);

        if (dir.Y > 0f)
            tMax = MathF.Min(tMax, (box.Top - from.Y) / dir.Y);
        else if (dir.Y < 0f)
            tMax = MathF.Min(tMax, (box.Bottom - from.Y) / dir.Y);

        tMax = Math.Clamp(tMax, 0f, 1f);
        return from + dir * tMax;
    }

    private static void DrawDiamondOutline(DrawingHandleScreen handle, Vector2 center, float size, Color color, float thickness)
    {
        var top = center + new Vector2(0, -size);
        var right = center + new Vector2(size, 0);
        var bottom = center + new Vector2(0, size);
        var left = center + new Vector2(-size, 0);

        handle.DrawLine(top, right, color);
        handle.DrawLine(right, bottom, color);
        handle.DrawLine(bottom, left, color);
        handle.DrawLine(left, top, color);

        // Cheap "thickness": draw a second concentric diamond one pixel out.
        if (thickness > 1f)
        {
            var s2 = size + 1f;
            var top2 = center + new Vector2(0, -s2);
            var right2 = center + new Vector2(s2, 0);
            var bottom2 = center + new Vector2(0, s2);
            var left2 = center + new Vector2(-s2, 0);
            handle.DrawLine(top2, right2, color);
            handle.DrawLine(right2, bottom2, color);
            handle.DrawLine(bottom2, left2, color);
            handle.DrawLine(left2, top2, color);
        }
    }

    private void ClearShader(DrawingHandleScreen handle)
    {
        // No-op placeholder to maintain compatibility with previous shader clearing behavior.
    }

    private void DrawShields(DrawingHandleScreen handle, TransformComponent xform, Matrix3x2 worldToShuttle)
    {
        // Placeholder for shield drawing - can be implemented later if needed
    }

    private void DrawShieldRing(DrawingHandleScreen handle, Vector2 position, float radius, Color color)
    {
        // Draw a ring with consistent thickness
        handle.DrawCircle(position, radius, color, false);
    }

    public void UpdateControllables(EntityUid console, FireControllableEntry[] controllables)
    {
        _activeConsole = console;
        _controllables = controllables;
    }

    public void UpdateSelectedWeapons(HashSet<NetEntity> selectedWeapons)
    {
        _selectedWeapons = selectedWeapons;
    }

    private Vector2 InverseScalePosition(Vector2 value)
    {
        // Account for UI scaling: value is unscaled, so adjust by UIScale
        var scaledValue = value * UIScale;
        return (scaledValue - MidPointVector) / MinimapScale;
    }

    private void DrawBlipShape(DrawingHandleScreen handle, Vector2 position, float size, Color color, RadarBlipShape shape)
    {
        switch (shape)
        {
            case RadarBlipShape.Circle:
                handle.DrawCircle(position, size, color);
                break;
            case RadarBlipShape.Square:
                var halfSize = size / 2;
                var rect = new UIBox2(
                    position.X - halfSize,
                    position.Y - halfSize,
                    position.X + halfSize,
                    position.Y + halfSize
                );
                handle.DrawRect(rect, color);
                break;
            case RadarBlipShape.Triangle:
                var points = new Vector2[]
                {
                    position + new Vector2(0, -size),
                    position + new Vector2(-size * 0.866f, size * 0.5f),
                    position + new Vector2(size * 0.866f, size * 0.5f)
                };
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, points, color);
                break;
            case RadarBlipShape.Star:
                DrawStar(handle, position, size, color);
                break;
            case RadarBlipShape.Diamond:
                var diamondPoints = new Vector2[]
                {
                    position + new Vector2(0, -size),
                    position + new Vector2(size, 0),
                    position + new Vector2(0, size),
                    position + new Vector2(-size, 0)
                };
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, diamondPoints, color);
                break;
            case RadarBlipShape.Hexagon:
                DrawHexagon(handle, position, size, color);
                break;
            case RadarBlipShape.Arrow:
                DrawArrow(handle, position, size, color);
                break;
            // Ring shapes are handled by DrawShieldRing for constant thickness
        }
    }

    private void DrawStar(DrawingHandleScreen handle, Vector2 position, float size, Color color)
    {
        var outerRadius = size;
        var innerRadius = size * 0.4f;
        var points = new List<Vector2>();

        for (var i = 0; i < 10; i++)
        {
            var angle = i * MathF.PI / 5;
            var radius = i % 2 == 0 ? outerRadius : innerRadius;
            points.Add(position + new Vector2(
                radius * MathF.Sin(angle),
                -radius * MathF.Cos(angle)
            ));
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, points.ToArray(), color);
    }

    private void DrawHexagon(DrawingHandleScreen handle, Vector2 position, float size, Color color)
    {
        var points = new List<Vector2>();

        for (var i = 0; i < 6; i++)
        {
            var angle = i * MathF.PI / 3;
            points.Add(position + new Vector2(
                size * MathF.Cos(angle),
                size * MathF.Sin(angle)
            ));
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, points.ToArray(), color);
    }

    private void DrawArrow(DrawingHandleScreen handle, Vector2 position, float size, Color color)
    {
        var points = new Vector2[]
        {
            position + new Vector2(0, -size),
            position + new Vector2(size * 0.5f, 0),
            position + new Vector2(0, size),
            position + new Vector2(-size * 0.5f, 0)
        };

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, points, color);
    }

    private void DrawSafeZoneRing(DrawingHandleScreen handle)
    {
        const float SafeZoneRadius = 5000f;
        var safeZoneColor = Color.LimeGreen.WithAlpha(0.8f);
        
        // Calculate the center position
        var centerPos = ScalePosition(Vector2.Zero);
        
        // Scale the radius according to the minimap scale
        var scaledRadius = SafeZoneRadius * MinimapScale;
        
        // Draw the ring
        handle.DrawCircle(centerPos, scaledRadius, safeZoneColor, filled: false);
    }

    private void TryUpdateCursorPosition(Vector2 relativePosition)
    {
        var currentTime = IoCManager.Resolve<IGameTiming>().CurTime.TotalSeconds;
        if (currentTime - _lastCursorUpdateTime < CursorUpdateInterval)
            return;

        _lastCursorUpdateTime = (float)currentTime;

        // Convert mouse position to world coordinates for missile tracking
        if (_coordinates == null || _rotation == null || OnRadarClick == null)
            return;

        var a = InverseScalePosition(relativePosition);
        var relativeWorldPos = new Vector2(a.X, -a.Y);
        relativeWorldPos = _rotation.Value.RotateVec(relativeWorldPos);
        var coords = _coordinates.Value.Offset(relativeWorldPos);

        // This will update the server of our cursor position without triggering actual firing
        OnRadarClick?.Invoke(coords);
    }

    /// <summary>
    /// Returns true if the mouse button is currently pressed down
    /// </summary>
    public bool IsMouseDown() => _isMouseDown;
}
