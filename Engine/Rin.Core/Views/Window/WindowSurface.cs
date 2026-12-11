using System.Numerics;
using Rin.Core.Graphics;
using Rin.Core.Graphics.Graph;
using Rin.Core.Graphics.Windows;
using Rin.Core.Graphics.Windows.Events;
using Rin.Core.Views.Events;
using Rin.Core.Views.Graphics;

namespace Rin.Core.Views.Window;

/// <summary>
///     A surface that displays views on a window, in logical units (window pixels divided by its scale)
/// </summary>
public class WindowSurface : Surface, IWindowSurface
{
    private bool _minimized;
    private float _scale;
    private Extent2D _size;

    public WindowSurface(IWindowRenderer renderer, IGraphicsModule? graphicsModule = null) : base(graphicsModule)
    {
        Renderer = renderer;
        _size = Renderer.GetRenderExtent();
        _scale = Window.GetScale();
    }

    public IWindow Window => Renderer.GetWindow();

    public IWindowRenderer Renderer { get; }

    public override void Init()
    {
        base.Init();
        Window.OnCursorButton += OnMouseButton;
        Window.OnCursorMoved += OnMouseMove;
        Window.OnScroll += OnScroll;
        Window.OnKey += OnKeyboard;
        Window.OnCharacter += OnCharacter;
        Window.OnTextPreedit += OnTextPreedit;
        Renderer.OnCollect += Collect;
        Window.OnResize += OnWindowResized;
        Window.OnCursorFocus += OnCursorFocus;
    }

    public override void Dispose()
    {
        base.Dispose();
        Window.OnResize -= OnWindowResized;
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
        Window.SetCursorPosition(position * _scale);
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
        Window.SetTypingRect(new Rect2D(caret.Offset * _scale, caret.Size * _scale));
    }

    public override Vector2 GetSize()
    {
        return ToLogical(new Vector2(_size.Width, _size.Height));
    }

    public override float GetScale()
    {
        return _scale;
    }

    private Vector2 ToLogical(Vector2 pixels)
    {
        return pixels / _scale;
    }

    private void Collect(IGraphCollector collector)
    {
        if (CollectCommands() is { } cmds) collector.Add(new WindowSurfaceCollectedData(cmds, Renderer, CommandLists));
    }

    protected void OnWindowResized(ResizeEvent e)
    {
        _size = Renderer.GetRenderExtent();
        // A DPI change always arrives as a resize, so this is where a new scale is picked up.
        _scale = Window.GetScale();
        _minimized = _size.Width == 0 || _size.Height == 0;
        if (!_minimized) ReceiveResize(new ResizeSurfaceEvent(this, GetSize()));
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