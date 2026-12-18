namespace NyxGui;

/// <summary>
/// Modern dark-slate design system palette and geometry tokens for flat / procedural UI
/// when no <see cref="NyxImageStyle"/> skin is applied.
/// </summary>
public sealed class NyxGuiTheme
{
	// ── Geometry Tokens ───────────────────────────────────────────────
	public float PanelRadius { get; init; } = 8f;
	public float ControlRadius { get; init; } = 6f;
	public float SmallRadius { get; init; } = 4f;

	// ── Surfaces & Elevation ──────────────────────────────────────────
	public NyxColor PanelBackground { get; init; } = NyxColor.FromRgb(24, 27, 34);
	public NyxColor PanelBackgroundElevated { get; init; } = NyxColor.FromRgb(31, 35, 45);
	public NyxColor PanelHeader { get; init; } = NyxColor.FromRgb(30, 34, 44);
	public NyxColor PanelBorder { get; init; } = NyxColor.FromRgb(54, 60, 74);
	public NyxColor PanelBorderSubtle { get; init; } = NyxColor.FromRgb(42, 47, 58);

	// ── Accent & Semantic ─────────────────────────────────────────────
	public NyxColor Accent { get; init; } = NyxColor.FromRgb(99, 132, 255);
	public NyxColor AccentHover { get; init; } = NyxColor.FromRgb(120, 150, 255);
	public NyxColor AccentPressed { get; init; } = NyxColor.FromRgb(78, 108, 232);
	public NyxColor AccentGlow { get; init; } = new(99, 132, 255, 72);
	public NyxColor Success { get; init; } = NyxColor.FromRgb(46, 204, 135);
	public NyxColor Warning { get; init; } = NyxColor.FromRgb(245, 179, 66);
	public NyxColor Danger { get; init; } = NyxColor.FromRgb(239, 83, 102);

	// ── Buttons ───────────────────────────────────────────────────────
	public NyxColor ButtonFace { get; init; } = NyxColor.FromRgb(42, 47, 60);
	public NyxColor ButtonFaceBottom { get; init; } = NyxColor.FromRgb(34, 38, 49);
	public NyxColor ButtonFaceHover { get; init; } = NyxColor.FromRgb(54, 61, 78);
	public NyxColor ButtonFaceHoverBottom { get; init; } = NyxColor.FromRgb(44, 50, 64);
	public NyxColor ButtonFacePressed { get; init; } = NyxColor.FromRgb(30, 34, 44);
	public NyxColor ButtonBorder { get; init; } = NyxColor.FromRgb(68, 76, 94);
	public NyxColor ButtonBorderHover { get; init; } = NyxColor.FromRgb(96, 110, 140);
	public NyxColor ButtonHighlight { get; init; } = new(255, 255, 255, 18);

	// ── Typography ────────────────────────────────────────────────────
	public NyxColor TextPrimary { get; init; } = NyxColor.FromRgb(238, 241, 248);
	public NyxColor TextMuted { get; init; } = NyxColor.FromRgb(148, 157, 176);
	public NyxColor TextOnAccent { get; init; } = NyxColor.FromRgb(255, 255, 255);

	// ── Scrollbars ────────────────────────────────────────────────────
	public NyxColor ScrollTrack { get; init; } = NyxColor.FromRgb(20, 22, 28);
	public NyxColor ScrollTrackDisabled { get; init; } = NyxColor.FromRgb(18, 20, 25);
	public NyxColor ScrollThumb { get; init; } = NyxColor.FromRgb(68, 75, 92);
	public NyxColor ScrollThumbDisabled { get; init; } = NyxColor.FromRgb(40, 44, 54);
	public NyxColor ScrollThumbHover { get; init; } = NyxColor.FromRgb(98, 108, 132);

	// ── Selection & Inputs ────────────────────────────────────────────
	public NyxColor CheckOn { get; init; } = NyxColor.FromRgb(99, 132, 255);
	public NyxColor Separator { get; init; } = NyxColor.FromRgb(46, 52, 65);
	public NyxColor InputBackground { get; init; } = NyxColor.FromRgb(17, 20, 26);
	public NyxColor InputBorder { get; init; } = NyxColor.FromRgb(56, 63, 79);
	public NyxColor InputBorderFocused { get; init; } = NyxColor.FromRgb(99, 132, 255);
	public NyxColor Caret { get; init; } = NyxColor.FromRgb(238, 241, 248);
	public NyxColor SelectionFill { get; init; } = new(99, 132, 255, 96);

	// ── Sliders & Progress ────────────────────────────────────────────
	public NyxColor SliderTrack { get; init; } = NyxColor.FromRgb(34, 38, 48);
	public NyxColor SliderFill { get; init; } = NyxColor.FromRgb(99, 132, 255);
	public NyxColor SliderThumb { get; init; } = NyxColor.FromRgb(236, 240, 250);
	public NyxColor ProgressTrack { get; init; } = NyxColor.FromRgb(20, 23, 30);
	public NyxColor ProgressFill { get; init; } = NyxColor.FromRgb(52, 202, 138);
	public NyxColor ProgressFillTop { get; init; } = NyxColor.FromRgb(74, 224, 158);

	// ── Overlays & Data ───────────────────────────────────────────────
	public NyxColor TooltipBackground { get; init; } = NyxColor.FromRgb(16, 18, 24);
	public NyxColor TooltipBorder { get; init; } = NyxColor.FromRgb(72, 80, 100);
	public NyxColor TableHeader { get; init; } = NyxColor.FromRgb(30, 34, 44);
	public NyxColor TableRowAlt { get; init; } = NyxColor.FromRgb(27, 30, 38);
	public NyxColor TableRowHover { get; init; } = NyxColor.FromRgb(38, 44, 58);
	public NyxColor TableGrid { get; init; } = NyxColor.FromRgb(42, 47, 58);
	public NyxColor GraphAxis { get; init; } = NyxColor.FromRgb(64, 72, 88);
	public NyxColor GraphLine { get; init; } = NyxColor.FromRgb(52, 202, 138);
	public NyxColor GraphLineSecondary { get; init; } = NyxColor.FromRgb(245, 166, 78);
	public NyxColor GraphLineTertiary { get; init; } = NyxColor.FromRgb(99, 168, 255);
	public NyxColor ComboDropdown { get; init; } = NyxColor.FromRgb(26, 30, 38);
	public NyxColor ComboItemHover { get; init; } = NyxColor.FromRgb(44, 52, 68);
	public NyxColor TabInactive { get; init; } = NyxColor.FromRgb(26, 30, 38);
	public NyxColor TabHover { get; init; } = NyxColor.FromRgb(36, 41, 53);
	public NyxColor TabActive { get; init; } = NyxColor.FromRgb(38, 44, 58);
}
