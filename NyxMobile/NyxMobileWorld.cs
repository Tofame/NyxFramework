using NyxAssets.Client;
using NyxAssets.Sprites;
using NyxAssets.Things;
using NyxDrawer;
using NyxDrawer.Appearance;
using NyxDrawer.Creatures;
using NyxDrawer.Effects;
using NyxDrawer.Items;
using NyxGameCore;
using NyxGameMap;
using NyxGui;
using NyxRender;
using Silk.NET.OpenGL;

namespace NyxMobile;

/// <summary>
/// Loads and renders the real Sandbox client world (things.json + Nyx.assets + map sectors +
/// shaders + player outfit/mount + magic effects) on Android OpenGL ES 3.0.
/// </summary>
public sealed class NyxMobileWorld : IDisposable
{
	private const float TilePx = 32f;
	private const float WalkDurationSec = 0.22f;

	private readonly GL _gl;
	private readonly SpriteRenderer _renderer;
	private ClientAssetBundle? _assets;
	private AssetDrawer? _drawer;
	private GameMap? _map;
	private ThingType? _playerOutfit;
	private ThingType? _mountOutfit;
	private ThingType? _castEffect;
	private CreatureOutfitAppearance _appearance;

	private int _tileX = 14450;
	private int _tileY = 14447;
	private int _tileZ = 7;
	private int _direction = 2; // South
	private bool _mounted;

	private bool _walking;
	private int _fromX, _fromY;
	private int _toX, _toY;
	private float _walkTimer;

	private float _shaderTime;
	private float _effectTime = -1f;
	private int _effectX, _effectY;

	public bool IsLoaded => _assets is not null && _drawer is not null && _map is not null;
	public string StatusMessage { get; private set; } = "Not loaded";
	public int TileX => _tileX;
	public int TileY => _tileY;
	public int TileZ => _tileZ;
	public bool IsMounted => _mounted;

	public NyxMobileWorld(GL gl, string? dataRoot)
	{
		_gl = gl;
		var cache = new SpriteRendererCacheOptions(
			maxResidentSprites: 6144,
			maxAtlasCount: 4,
			maxIdleFrames: 600);
		_renderer = new SpriteRenderer(gl, 640, 480, cache);
		TryLoad(dataRoot);
	}

	private void TryLoad(string? dataRoot)
	{
		if (string.IsNullOrEmpty(dataRoot))
		{
			StatusMessage = "No storage directory";
			return;
		}

		var thingsPath = Path.Combine(dataRoot, "assets", "things.json");
		var assetsPath = Path.Combine(dataRoot, "assets", "Nyx.assets");
		var sectorsPath = Path.Combine(dataRoot, "sectors");
		var shadersDir = Path.Combine(dataRoot, "shaders");

		if (!File.Exists(thingsPath) || !File.Exists(assetsPath))
		{
			StatusMessage = $"Push assets to {dataRoot}";
			return;
		}

		try
		{
			var readOptions = new ClientDataReadOptions
			{
				ClientVersion = new ClientDataVersion(1098),
				ExtendedSpriteIds = true,
				TransparentSprites = false,
				ImprovedAnimations = true,
				OutfitFrameGroups = true,
			};

			var archive = AssetArchive.OpenReadOnlyFile(assetsPath, preloadPages: false);
			archive.SetMaxCachedPages(16);
			var catalog = ThingCatalog.LoadJson(thingsPath, readOptions);

			_assets = new ClientAssetBundle(catalog, archive, disposeSprites: true);
			_drawer = new AssetDrawer(_assets, _renderer);
			_map = new GameMap { SectorsDirectory = sectorsPath };

			var outfitDefault = Path.Combine(shadersDir, "outfit_default_fragment.frag");
			if (File.Exists(outfitDefault))
				_renderer.Shaders.RegisterOutfitShaderFromFragmentFile("outfit_default", outfitDefault);

			var outfitGold = Path.Combine(shadersDir, "outfit_gold_fragment.frag");
			if (File.Exists(outfitGold))
				_renderer.Shaders.RegisterOutfitShaderFromFragmentFile("outfit_gold", outfitGold);

			_appearance = new CreatureOutfitAppearance(
				lookType: 142,
				lookHead: 77,
				lookBody: 100,
				lookLegs: 113,
				lookFeet: 105,
				lookAddons: 0,
				lookMount: 761);

			_playerOutfit = catalog.TryGetOutfit(142);
			_mountOutfit = catalog.TryGetOutfit(761);
			_castEffect = catalog.TryGetEffect(15) ?? catalog.TryGetEffect(1);
			StatusMessage = "Sandbox world loaded!";
		}
		catch (Exception ex)
		{
			StatusMessage = $"Load error: {ex.Message}";
		}
	}

	public void ToggleMount()
	{
		if (_mountOutfit is not null)
			_mounted = !_mounted;
	}

	public void TriggerCastEffect()
	{
		_effectTime = 0f;
		_effectX = _tileX;
		_effectY = _tileY;
	}

	public void Update(float dt, NyxDirection8 moveDir)
	{
		_shaderTime += dt;

		if (_effectTime >= 0f)
		{
			_effectTime += dt;
			if (_effectTime > 0.7f)
				_effectTime = -1f;
		}

		if (_walking)
		{
			_walkTimer += dt;
			if (_walkTimer >= WalkDurationSec)
			{
				_tileX = _toX;
				_tileY = _toY;
				_walking = false;
				_walkTimer = 0f;
			}
		}

		if (!_walking && moveDir != NyxDirection8.None && _map is not null)
		{
			var (dx, dy) = ToStep(moveDir);
			if (dx != 0 || dy != 0)
			{
				if (Math.Abs(dx) > Math.Abs(dy))
					_direction = dx < 0 ? 3 : 1; // West / East
				else
					_direction = dy < 0 ? 0 : 2; // North / South

				var nx = _tileX + dx;
				var ny = _tileY + dy;
				if (_map.IsInside(new Position(nx, ny, _tileZ)))
				{
					_fromX = _tileX;
					_fromY = _tileY;
					_toX = nx;
					_toY = ny;
					_walkTimer = 0f;
					_walking = true;
				}
			}
		}
	}

	public void Render(NyxRect viewBounds, int screenH, float density)
	{
		if (!IsLoaded || viewBounds.Width <= 0 || viewBounds.Height <= 0)
			return;

		// Zoom pixel art cleanly so 32x32 sprites are readable on high-DPI phones.
		var zoom = Math.Max(2f, density * 1.05f);
		var worldW = Math.Max(64, (int)MathF.Round(viewBounds.Width / zoom));
		var worldH = Math.Max(64, (int)MathF.Round(viewBounds.Height / zoom));

		var glY = screenH - (viewBounds.Y + viewBounds.Height);
		_gl.Viewport(viewBounds.X, glY, (uint)viewBounds.Width, (uint)viewBounds.Height);
		_gl.Enable(EnableCap.ScissorTest);
		_gl.Scissor(viewBounds.X, glY, (uint)viewBounds.Width, (uint)viewBounds.Height);
		_gl.Enable(EnableCap.Blend);
		_gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
		_gl.Disable(EnableCap.DepthTest);

		_renderer.UpdateViewport(worldW, worldH);
		_renderer.BeginFrame(_shaderTime);

		var walkT = _walking ? Math.Clamp(_walkTimer / WalkDurationSec, 0f, 1f) : 0f;
		var playerWorldX = _walking ? _fromX + (_toX - _fromX) * walkT : _tileX;
		var playerWorldY = _walking ? _fromY + (_toY - _fromY) * walkT : _tileY;

		var camXf = playerWorldX - (worldW / TilePx) * 0.5f + 0.5f;
		var camYf = playerWorldY - (worldH / TilePx) * 0.5f + 0.5f;

		var minTx = Math.Max(0, (int)MathF.Floor(camXf) - 2);
		var minTy = Math.Max(0, (int)MathF.Floor(camYf) - 2);
		var maxTx = (int)MathF.Ceiling(camXf + worldW / TilePx) + 2;
		var maxTy = (int)MathF.Ceiling(camYf + worldH / TilePx) + 2;

		var things = _assets!.Things;
		var drawer = _drawer!;
		var map = _map!;
		var animFrame = (uint)(_shaderTime * 6f);
		var playerStackX = _walking ? _toX : _tileX;
		var playerStackY = _walking ? _toY : _tileY;

		// Pass 1: Ground tiles
		for (var ty = minTy; ty <= maxTy; ty++)
		{
			var sy = (ty - camYf) * TilePx;
			for (var tx = minTx; tx <= maxTx; tx++)
			{
				var sx = (tx - camXf) * TilePx;
				var tile = map.GetTile(new Position(tx, ty, _tileZ));
				if (tile.HasGround && things.TryGetItem(tile.GroundId) is { } groundThing)
				{
					drawer.Items.Draw(new ItemDrawRequest
					{
						Item = groundThing,
						AnchorX = sx,
						AnchorY = sy,
						PatternX = (uint)(tx % Math.Max(1, (int)groundThing.FrameGroups[0].PatternX)),
						PatternY = (uint)(ty % Math.Max(1, (int)groundThing.FrameGroups[0].PatternY)),
						Frame = animFrame,
					});
				}
			}
		}

		// Pass 2: Bottom/common items + player + top items
		for (var ty = minTy; ty <= maxTy; ty++)
		{
			var sy = (ty - camYf) * TilePx;
			for (var tx = minTx; tx <= maxTx; tx++)
			{
				var sx = (tx - camXf) * TilePx;
				var tile = map.GetTile(new Position(tx, ty, _tileZ));
				var items = tile.Items;

				for (var i = 0; i < items.Count; i++)
				{
					var it = items[i];
					if (things.TryGetItem((ushort)it.ItemTypeId) is not { } thing || thing.IsOnTop)
						continue;
					drawer.Items.Draw(new ItemDrawRequest
					{
						Item = thing,
						AnchorX = sx,
						AnchorY = sy,
						Frame = animFrame,
					});
				}

				if (tx == playerStackX && ty == playerStackY && _playerOutfit is not null)
				{
					var px = (playerWorldX - camXf) * TilePx;
					var py = (playerWorldY - camYf) * TilePx;
					var walkPhase = _walking ? (uint)(1 + (int)(walkT * 4f)) : 0u;
					drawer.Creatures.Draw(new CreatureDrawRequest
					{
						Outfit = _playerOutfit,
						Mount = _mountOutfit,
						Mounted = _mounted,
						Appearance = _appearance,
						AnchorX = px,
						AnchorY = py,
						Direction = _direction,
						WalkPhase = walkPhase,
					});
				}

				if (_effectTime >= 0f && _castEffect is not null && tx == _effectX && ty == _effectY)
				{
					drawer.Effects.Draw(new EffectDrawRequest
					{
						Effect = _castEffect,
						AnchorX = sx,
						AnchorY = sy,
						TileX = tx,
						TileY = ty,
						Frame = (uint)(_effectTime * 14f),
					});
				}

				for (var i = 0; i < items.Count; i++)
				{
					var it = items[i];
					if (things.TryGetItem((ushort)it.ItemTypeId) is not { } thing || !thing.IsOnTop)
						continue;
					drawer.Items.Draw(new ItemDrawRequest
					{
						Item = thing,
						AnchorX = sx,
						AnchorY = sy,
						Frame = animFrame,
					});
				}
			}
		}

		_renderer.EndFrame();
		_gl.Disable(EnableCap.ScissorTest);
	}

	private static (int Dx, int Dy) ToStep(NyxDirection8 dir) => dir switch
	{
		NyxDirection8.North => (0, -1),
		NyxDirection8.NorthEast => (1, -1),
		NyxDirection8.East => (1, 0),
		NyxDirection8.SouthEast => (1, 1),
		NyxDirection8.South => (0, 1),
		NyxDirection8.SouthWest => (-1, 1),
		NyxDirection8.West => (-1, 0),
		NyxDirection8.NorthWest => (-1, -1),
		_ => (0, 0),
	};

	public void Dispose()
	{
		_assets?.Dispose();
		_renderer.Dispose();
	}
}
