using NyxGui;
using Silk.NET.Input;

namespace Sandbox.UI.Inventory;

/// <summary>OT-style prompt: how many stackable items to drop when releasing on another slot.</summary>
public sealed class ItemMoveAmountDialog
{
    private const int PanelW = 300;
    private const int PanelH = 166;

    private readonly NyxContainer _root;
    private readonly NyxCard _panel;
    private readonly NyxLabel _countLabel;
    private readonly NyxSlider _slider;
    private readonly NyxButton _btnOne;
    private readonly NyxButton _btnHalf;
    private readonly NyxButton _btnMax;
    private readonly NyxButton _ok;
    private readonly NyxButton _cancel;
    private Action<ushort?>? _callback;
    private ushort _maxCount;
    private readonly StackAmountTyping _typing = new();
    private bool _syncingSlider;
    private bool _enterWasDown;
    private bool _escapeWasDown;

    public ItemMoveAmountDialog(int viewportWidth, int viewportHeight)
    {
        _root = new NyxContainer(new NyxRect(0, 0, viewportWidth, viewportHeight))
        {
            Visible = false,
        };

        var panelBounds = new NyxRect(0, 0, PanelW, PanelH);
        _panel = new NyxCard(panelBounds)
        {
            Title = "How many to move?",
            HeaderHeight = 34,
            ShowShadow = true,
        };

        _countLabel = new NyxLabel { Align = NyxTextAlign.TopCenter }
            .AnchorTop()
            .AnchorLeft()
            .AnchorRight()
            .FixedHeight(20)
            .Margin(14, 42, 14, 0);
        _countLabel.Text = "1";
        _countLabel.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _countLabel));

        _slider = new NyxSlider { Minimum = 1, Maximum = 1, Value = 1 }
            .AnchorTop()
            .AnchorLeft()
            .AnchorRight()
            .FixedHeight(24)
            .Margin(16, 66, 16, 0);
        _slider.ValueChanged += OnSliderChanged;
        _slider.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _slider));

        _btnOne = new NyxButton { Label = "1" }
            .AnchorTop()
            .AnchorLeft()
            .FixedSize(46, 22)
            .Margin(16, 96, 0, 0);
        _btnOne.Click += (_, _) => SetQuickAmount(1);
        _btnOne.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _btnOne));

        _btnHalf = new NyxButton { Label = "Half" }
            .AnchorTop()
            .AnchorLeft()
            .FixedSize(56, 22)
            .Margin(68, 96, 0, 0);
        _btnHalf.Click += (_, _) => SetQuickAmount((ushort)Math.Max(1, _maxCount / 2));
        _btnHalf.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _btnHalf));

        _btnMax = new NyxButton { Label = "Max" }
            .AnchorTop()
            .AnchorLeft()
            .FixedSize(52, 22)
            .Margin(130, 96, 0, 0);
        _btnMax.Click += (_, _) => SetQuickAmount(_maxCount);
        _btnMax.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _btnMax));

        _ok = new NyxButton { Label = "OK", IsPrimary = true }
            .AnchorRight()
            .AnchorBottom()
            .FixedSize(72, 28)
            .Margin(0, 0, 90, 12);
        _ok.Click += (_, _) => Confirm();
        _ok.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _ok));

        _cancel = new NyxButton { Label = "Cancel" }
            .AnchorRight()
            .AnchorBottom()
            .FixedSize(70, 28)
            .Margin(0, 0, 14, 12);
        _cancel.Click += (_, _) => Cancel();
        _cancel.SetBounds(NyxLayoutResolver.Resolve(panelBounds, _cancel));

        _panel.AddChild(_countLabel);
        _panel.AddChild(_slider);
        _panel.AddChild(_btnOne);
        _panel.AddChild(_btnHalf);
        _panel.AddChild(_btnMax);
        _panel.AddChild(_ok);
        _panel.AddChild(_cancel);
        _root.AddChild(_panel);
        _panel.SetBounds(CenterPanel(viewportWidth, viewportHeight));
    }

    public NyxContainer Root => _root;

    public bool IsOpen => _root.Visible;

    public void UpdateViewport(int width, int height)
    {
        if (width <= 0 || height <= 0)
            return;

        _root.SetBounds(new NyxRect(0, 0, width, height));
        _panel.SetBounds(CenterPanel(width, height));
    }

    public void Show(ushort maxCount, ushort? initialAmount, Action<ushort?> callback)
    {
        if (maxCount <= 1)
        {
            callback(maxCount);
            return;
        }

        _maxCount = maxCount;
        _callback = callback;
        _typing.Clear();
        if (initialAmount is ushort seed && seed >= 1 && seed <= maxCount)
            _typing.AppendDigitSequence(seed, maxCount);

        _slider.Minimum = 1;
        _slider.Maximum = maxCount;
        SyncSliderFromTyping(defaultToMax: initialAmount is null);
        _enterWasDown = false;
        _escapeWasDown = false;
        _root.Visible = true;
    }

    public void HandleKeyboard(IKeyboard keyboard)
    {
        if (!IsOpen)
            return;

        var enterDown = keyboard.IsKeyPressed(Key.Enter) || keyboard.IsKeyPressed(Key.KeypadEnter);
        if (enterDown && !_enterWasDown)
            Confirm();
        _enterWasDown = enterDown;

        var escapeDown = keyboard.IsKeyPressed(Key.Escape);
        if (escapeDown && !_escapeWasDown)
            Cancel();
        _escapeWasDown = escapeDown;

        if (StackDigitInput.TryPoll(keyboard, out var digit))
        {
            _typing.AppendDigit(digit, _maxCount);
            SyncSliderFromTyping(defaultToMax: false);
        }
    }

    public void Paint(INyxGuiPainter painter, NyxGuiTheme theme)
    {
        if (!IsOpen)
            return;

        painter.FillRect(_root.Bounds, new NyxColor(0, 0, 0, 140));
        _root.Paint(painter, theme);
    }

    private void SetQuickAmount(ushort amount)
    {
        _typing.Clear();
        _syncingSlider = true;
        _slider.Value = Math.Clamp(amount, (ushort)1, _maxCount);
        _syncingSlider = false;
        UpdateCountLabel();
    }

    private void OnSliderChanged(object? sender, NyxSliderValueChangedEventArgs e)
    {
        if (_syncingSlider)
            return;

        _typing.Clear();
        var i = (int)MathF.Round(Math.Clamp(e.Value, 1, _maxCount));
        if (Math.Abs(_slider.Value - i) > 0.01f)
        {
            _syncingSlider = true;
            _slider.Value = i;
            _syncingSlider = false;
        }
        UpdateCountLabel();
    }

    private void SyncSliderFromTyping(bool defaultToMax)
    {
        _syncingSlider = true;
        if (_typing.TryGetAmount(_maxCount) is ushort typed)
            _slider.Value = typed;
        else if (defaultToMax)
            _slider.Value = _maxCount;
        _syncingSlider = false;

        UpdateCountLabel();
    }

    private void UpdateCountLabel() =>
        _countLabel.Text = $"{(int)MathF.Round(_slider.Value)} / {_maxCount}";

    private void Confirm()
    {
        if (!IsOpen)
            return;

        var amount = (ushort)Math.Clamp((int)MathF.Round(_slider.Value), 1, _maxCount);
        _root.Visible = false;
        var cb = _callback;
        _callback = null;
        cb?.Invoke(amount);
    }

    private void Cancel()
    {
        if (!IsOpen)
            return;

        _root.Visible = false;
        var cb = _callback;
        _callback = null;
        cb?.Invoke(null);
    }

    private static NyxRect CenterPanel(int viewportWidth, int viewportHeight)
    {
        var x = Math.Max(0, (viewportWidth - PanelW) / 2);
        var y = Math.Max(0, (viewportHeight - PanelH) / 2);
        return new NyxRect(x, y, PanelW, PanelH);
    }
}
