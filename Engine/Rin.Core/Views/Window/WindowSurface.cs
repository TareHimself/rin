using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Graphics.Graph;
using Rin.Core.Graphics.Windows;
using Rin.Core.Graphics.Windows.Events;
using Rin.Core.Views.Events;
using Rin.Core.Views.Graphics;

namespace Rin.Core.Views.Window;

/// <summary>
///     A surface that displays views on a window, in logical units (window pixels divided by <see cref="GetScale" />)
/// </summary>
/// <remarks>
///     Every conversion goes through <see cref="GetScale" />, so a subclass can override it to opt out of the
///     window's DPI (return 1) or apply its own, calling <see cref="NotifyScaleChanged" /> when its value changes.
/// </remarks>
public class WindowSurface : Surface, IWindowSurface
{
    private bool _minimized;
    private Vector2 _sentSize;
    private Extent2D _size;

    public WindowSurface(IWindowRenderer renderer, IGraphicsModule? graphicsModule = null) : base(graphicsModule)
    {
        Renderer = renderer;
        _size = Renderer.GetRenderExtent();
    }

    public IWindow Window => Renderer.GetWindow();

    public IWindowRenderer Renderer { get; }

    public override void Init()
    {
        base.Init();
        // Views are laid out at this size as they are added; set here because GetScale is virtual.
        _sentSize = GetSize();
        Window.OnCursorButton += OnMouseButton;
        Window.OnCursorMoved += OnMouseMove;
        Window.OnScroll += OnScroll;
        Window.OnKey += OnKeyboard;
        Window.OnCharacter += OnCharacter;
        Window.OnTextPreedit += OnTextPreedit;
        Renderer.OnCollect += Collect;
        Window.OnResize += OnWindowResized;
        Window.OnScaleChanged += OnWindowScaleChanged;
        Window.OnCursorFocus += OnCursorFocus;
    }

    public override void Dispose()
    {
        base.Dispose();
        Window.OnResize -= OnWindowResized;
        Window.OnScaleChanged -= OnWindowScaleChanged;
        Renderer.OnCollect -= Collect;
        Window.OnCursorButton -= OnMouseButton;
        Window.OnCursorMoved -= OnMouseMove;
        Window.OnScroll -= OnScroll;
        Window.OnKey -= OnKeyboard;
        Window.OnCharacter -= OnCharacter;
        Window.OnTextPreedit -= OnTextPreedit;
        Window.OnCursorFocus -= OnCursorFocus;
    }

    public override Vector2 GetCursorPosition()
    {
        return ToLogical(Window.GetCursorPosition());
    }

    public override void SetCursorPosition(Vector2 position)
    {
        Window.SetCursorPosition(position * GetScale());
    }

    public override void StartTyping(View view)
    {
        Window.StartTyping();
    }

    public override void StopTyping(View view)
    {
        Window.StopTyping();
    }

    public override void SetTypingRect(View view, in Rect2D caret)
    {
        var scale = GetScale();
        Window.SetTypingRect(new Rect2D(caret.Offset * scale, caret.Size * scale));
    }

    public override Vector2 GetSize()
    {
        return ToLogical(new Vector2(_size.Width, _size.Height));
    }

    public override float GetScale()
    {
        return Window.GetScale();
    }

    /// <summary>
    ///     Lays views out again at the new logical size, for a subclass whose <see cref="GetScale" /> changed.
    /// </summary>
    protected void NotifyScaleChanged()
    {
        SendSize();
    }

    private Vector2 ToLogical(Vector2 pixels)
    {
        return pixels / GetScale();
    }

    // A DPI change raises both a resize and a scale change; only the first one changes the logical size.
    private void SendSize()
    {
        if (_minimized) return;
        var size = GetSize();
        if (size == _sentSize) return;
        _sentSize = size;
        ReceiveResize(new ResizeSurfaceEvent(this, size));
    }

    private void Collect(IGraphCollector collector)
    {
        if (CollectCommands() is { } cmds) collector.Add(new WindowSurfaceCollectedData(cmds, Renderer, CommandLists));
    }

    protected void OnWindowResized(ResizeEvent e)
    {
        _size = Renderer.GetRenderExtent();
        _minimized = _size.Width == 0 || _size.Height == 0;
        SendSize();
    }

    private void OnWindowScaleChanged(ScaleChangedEvent e)
    {
        NotifyScaleChanged();
    }

    protected void OnKeyboard(KeyEvent e)
    {
        ReceiveKeyboard(new KeyboardSurfaceEvent(this, e.Key, e.State, e.Modifiers));
    }

    protected void OnCharacter(CharacterEvent e)
    {
        ReceiveCharacter(new CharacterSurfaceEvent(this, e.Data, e.Modifiers));
    }

    protected void OnTextPreedit(TextPreeditEvent e)
    {
        ReceiveTextPreedit(new TextPreeditSurfaceEvent(this, e.Text, e.CaretStart, e.CaretEnd));
    }

    protected void OnMouseButton(CursorButtonEvent e)
    {
        switch (e.State)
        {
            case InputState.Released:
                ReceiveCursorUp(new CursorUpSurfaceEvent(this, e.Button, ToLogical(e.Position)));
                break;
            case InputState.Pressed:
                ReceiveCursorDown(new CursorDownSurfaceEvent(this, e.Button, ToLogical(e.Position)));
                break;
            case InputState.Repeat:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    protected void OnMouseMove(CursorMoveEvent e)
    {
        ReceiveCursorMove(new CursorMoveSurfaceEvent(this, ToLogical(e.Position)));
    }

    protected void OnScroll(ScrollEvent e)
    {
        ReceiveScroll(new ScrollSurfaceEvent(this, ToLogical(e.Position), ToLogical(e.Delta)));
    }

    protected void OnCursorFocus(FocusEvent e)
    {
        if (e.IsFocused)
            ReceiveCursorEnter(new CursorMoveSurfaceEvent(this, GetCursorPosition()));
        else
            ReceiveCursorLeave();
    }
}