using System;
using System.Collections.Generic;
using System.IO;
using DuiNative.Binary;
using DuiNative.Contracts;
using DuiNative.Layout;
using DuiNative.Native;
using DuiNative.Renderer.ImGui;
using DuiNative.Runtime;
using UnityEngine;

namespace DuiNative.Host.Unity;

public sealed class DuiUnityHostBehaviour : MonoBehaviour
{
    private DuiNativeContext? _native;
    private DuiDocumentInstance? _document;
    private DuiYogaLayoutEngine? _layout;
    private DuiImGuiRenderer? _componentRenderer;
    private UnityDrawDataRenderer? _drawRenderer;
    private int _lastWidth;
    private int _lastHeight;
    private IDuiModelAdapter? _model;
    private string? _sourcePath;
    private DateTime _sourceWriteUtc;
    private float _nextHotReloadPoll;
    private readonly List<IDuiGameInputBlocker> _inputBlockers = new List<IDuiGameInputBlocker>();
    private bool _lastMouseBlocked;
    private bool _lastKeyboardBlocked;

    public static DuiUnityHostBehaviour? Instance { get; private set; }
    public bool IsOpen { get; private set; }
    public bool CapturesMouse => IsOpen && (_native?.WantsCaptureMouse ?? false);
    public bool CapturesKeyboard => IsOpen &&
        ((_native?.WantsCaptureKeyboard ?? false) || (_native?.KeyCaptureActive ?? false));
    public bool BlockGameInputWhileOpen { get; set; } = true;
    public bool BlocksGameInput => IsOpen && BlockGameInputWhileOpen;
    public event Action<string>? HotReloaded;
    public event Action<Exception>? HotReloadFailed;
    public event Action<Exception>? RuntimeFailed;

    public static DuiUnityHostBehaviour Create()
    {
        if (Instance != null)
        {
            return Instance;
        }

        var gameObject = new GameObject("DuiNative.Host.v1");
        DontDestroyOnLoad(gameObject);
        Instance = gameObject.AddComponent<DuiUnityHostBehaviour>();
        Instance.Initialize();
        return Instance;
    }

    public void Open(DuiDocument document, IDuiModelAdapter model)
    {
        CloseDocument();
        if (_native == null)
        {
            Initialize();
        }

        _model = model;
        _document = new DuiDocumentInstance(document, model);
        _layout = new DuiYogaLayoutEngine();
        _componentRenderer = new DuiImGuiRenderer(_document, _native!);
        IsOpen = true;
        NotifyInputBlockers();
    }

    public void OpenFile(string path, IDuiModelAdapter model, bool hotReload = true)
    {
        var absolute = Path.GetFullPath(path);
        Open(DuibReader.Read(absolute), model);
        if (hotReload)
        {
            _sourcePath = absolute;
            _sourceWriteUtc = File.GetLastWriteTimeUtc(absolute);
        }
    }

    public void Toggle()
    {
        SetOpen(!IsOpen);
    }

    public void SetOpen(bool open)
    {
        var next = open && _document != null;
        if (IsOpen == next) return;
        IsOpen = next;
        if (!IsOpen)
        {
            _drawRenderer?.Clear();
            _native?.ResetInput();
        }
        NotifyInputBlockers();
    }

    public IDisposable RegisterInputBlocker(IDuiGameInputBlocker blocker)
    {
        if (blocker == null) throw new ArgumentNullException(nameof(blocker));
        if (!_inputBlockers.Contains(blocker)) _inputBlockers.Add(blocker);
        NotifyInputBlocker(blocker, true);
        return new DuiInputBlockerRegistration(() =>
        {
            blocker.SetBlocked(false, false);
            _inputBlockers.Remove(blocker);
        });
    }

    private void Initialize()
    {
        _native = new DuiNativeContext();
        DuiSystemFontResolver.TryLoad(_native);
        _drawRenderer = new UnityDrawDataRenderer(_native);
    }

    private void Update()
    {
        if (!(_native?.KeyCaptureActive ?? false) && Input.GetKeyDown(KeyCode.F8))
        {
            Toggle();
        }

        if (!IsOpen || _native == null || _document == null)
        {
            return;
        }


        try
        {
            PollHotReload();

            DuiUnityInput.Update(_native);
            var bindingChanges = _document.UpdateBindings();
            if (bindingChanges != 0 || Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                _layout!.Calculate(_document.Roots, Screen.width, Screen.height, 1);
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
            }

            _componentRenderer!.Render(
                _document.Roots,
                new DuiRenderContext(Screen.width, Screen.height, Time.unscaledDeltaTime, 1));
            _drawRenderer!.Update(Screen.width, Screen.height);
            NotifyInputBlockers();
        }
        catch (Exception exception)
        {
            RuntimeFailed?.Invoke(exception);
        }
    }

    private void PollHotReload()
    {
        if (_sourcePath == null || _model == null || Time.unscaledTime < _nextHotReloadPoll)
        {
            return;
        }
        _nextHotReloadPoll = Time.unscaledTime + 0.25f;
        DateTime writeUtc;
        try
        {
            writeUtc = File.GetLastWriteTimeUtc(_sourcePath);
        }
        catch (Exception exception)
        {
            HotReloadFailed?.Invoke(exception);
            return;
        }
        if (writeUtc <= _sourceWriteUtc) return;
        _sourceWriteUtc = writeUtc;
        try
        {
            var definition = DuibReader.Read(_sourcePath);
            var nextDocument = new DuiDocumentInstance(definition, _model);
            var nextLayout = new DuiYogaLayoutEngine();
            var nextRenderer = new DuiImGuiRenderer(nextDocument, _native!);
            nextDocument.UpdateBindings();
            nextLayout.Calculate(nextDocument.Roots, Screen.width, Screen.height, 1);

            _componentRenderer?.Dispose();
            _layout?.Dispose();
            _document?.Dispose();
            _document = nextDocument;
            _layout = nextLayout;
            _componentRenderer = nextRenderer;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            HotReloaded?.Invoke(_sourcePath);
        }
        catch (Exception exception)
        {
            HotReloadFailed?.Invoke(exception);
        }
    }

    private void OnDestroy()
    {
        CloseDocument();
        _drawRenderer?.Dispose();
        _native?.Dispose();
        _drawRenderer = null;
        _native = null;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void CloseDocument()
    {
        IsOpen = false;
        _drawRenderer?.Clear();
        _native?.ResetInput();
        _componentRenderer?.Dispose();
        _layout?.Dispose();
        _document?.Dispose();
        _componentRenderer = null;
        _layout = null;
        _document = null;
        _model = null;
        _sourcePath = null;
        _sourceWriteUtc = default;
        NotifyInputBlockers();
    }

    private void NotifyInputBlockers()
    {
        var blockMouse = IsOpen && (BlockGameInputWhileOpen || CapturesMouse);
        var blockKeyboard = IsOpen && (BlockGameInputWhileOpen || CapturesKeyboard);
        if (blockMouse == _lastMouseBlocked && blockKeyboard == _lastKeyboardBlocked) return;
        _lastMouseBlocked = blockMouse;
        _lastKeyboardBlocked = blockKeyboard;
        foreach (var blocker in _inputBlockers) NotifyInputBlocker(blocker, false);
    }

    private void NotifyInputBlocker(IDuiGameInputBlocker blocker, bool force)
    {
        try
        {
            blocker.SetBlocked(
                IsOpen && (BlockGameInputWhileOpen || CapturesMouse),
                IsOpen && (BlockGameInputWhileOpen || CapturesKeyboard));
        }
        catch (Exception exception)
        {
            if (force) throw;
            RuntimeFailed?.Invoke(exception);
        }
    }
}
