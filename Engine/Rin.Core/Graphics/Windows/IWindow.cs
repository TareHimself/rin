using System.Numerics;
using Rin.Core.Graphics.Windows.Events;

namespace Rin.Core.Graphics.Windows;

public interface IWindow : IDisposable
{
    public IWindow? Parent { get; }

    public bool IsFullscreen { get; }
    public event Action<KeyEvent>? OnKey;
    public event Action<CursorMoveEvent>? OnCursorMoved;
    public event Action<CursorButtonEvent>? OnCursorButton;
    public event Action<FocusEvent>? OnCursorFocus;

    public event Action<FocusEvent>? OnKeyboardFocus;
    public event Action<ScrollEvent>? OnScroll;
    public event Action<ResizeEvent>? OnResize;

    /// <summary>
    ///     <see cref="GetScale" /> changed, raised right after the resize that carried the change.
    /// </summary>
    public event Action<ScaleChangedEvent>? OnScaleChanged;

    public event Action<CloseEvent>? OnClose;
    public event Action<CharacterEvent>? OnCharacter;
    public event Action<TextPreeditEvent>? OnTextPreedit;
    public event Action<MaximizeEvent>? OnMaximize;
    public event Action<RefreshEvent>? OnRefresh;
    public event Action<MinimizeEvent>? OnMinimize;
    /// <summary>
    ///     A drag entered, moved over or left the window. Nothing is raised, and every drag is refused, until
    ///     <see cref="OnDrop" /> has a handler.
    /// </summary>
    public event Action<DragEvent>? OnDragEnter;

    public event Action<DragEvent>? OnDragOver;
    public event Action? OnDragLeave;
    public event Action<DropEvent>? OnDrop;

    public void SetHitTestCallback(Func<WindowHitTestResult, IWindow>? callback);

    /// <summary>
    ///     Gets the position of the cursor relative to the drawable area of this window
    /// </summary>
    public Vector2 GetCursorPosition();

    /// <summary>
    ///     Sets the position of the cursor relative to the drawable area of this window
    /// </summary>
    public void SetCursorPosition(in Vector2 position);


    public void SetFullscreen(bool state);

    /// <summary>
    ///     Sets the size of this window
    /// </summary>
    public void SetSize(in Extent2D size);

    /// <summary>
    ///     Gets the rect for the drawable area of this window
    /// </summary>
    public Extent2D GetSize();

    /// <summary>
    ///     How many pixels make one logical unit on this window's monitor, 1 at the platform's default DPI.
    /// </summary>
    public float GetScale();

    public IWindow CreateChild(string name, in Extent2D extent, WindowFlags flags = WindowFlags.Visible);

    /// <summary>
    ///     Turns text input on. Until then the window reports no <see cref="OnCharacter" /> or
    ///     <see cref="OnTextPreedit" /> events.
    /// </summary>
    public void StartTyping();

    public void StopTyping();

    /// <summary>
    ///     Where the text caret is, in window pixels, so the input method can place its popup next to it.
    /// </summary>
    public void SetTypingRect(in Rect2D caret);

    public event Action? OnDispose;
}