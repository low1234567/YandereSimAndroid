using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Self-contained drop-in replacement for UnityEngine.Input on Android.
/// Provides a left floating virtual thumbstick, right-half screen camera drag,
/// and on-screen action buttons without needing external UI prefabs.
/// </summary>
public class MobileInput : MonoBehaviour
{
    private static MobileInput _instance;

    // Virtual axis states
    private static Vector2 _moveAxis;
    private static Vector2 _lookDelta;

    // Virtual key state tracking (Down / Held / Up)
    private static readonly HashSet<KeyCode> _keysHeld = new HashSet<KeyCode>();
    private static readonly HashSet<KeyCode> _keysDown = new HashSet<KeyCode>();
    private static readonly HashSet<KeyCode> _keysUp = new HashSet<KeyCode>();

    // Touch finger tracking
    private int _leftFingerId = -1;
    private Vector2 _leftOrigin;
    private Vector2 _leftCurrent;

    private int _rightFingerId = -1;
    private Vector2 _rightLastPos;

    // Tunables for 20:9 displays (e.g., Moto Edge 20 Pro)
    private const float StickMaxRadius = 110f;
    private const float SprintThreshold = 0.85f;
    private const float LookSensitivity = 0.22f;

    private struct ActionButton
    {
        public string Label;
        public KeyCode Key;
        public Rect NormalizedRect; // 0..1 screen space
    }

    private ActionButton[] _buttons;
    private GUIStyle _btnStyle;
    private Texture2D _circleTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (_instance != null) return;
        GameObject go = new GameObject("[MobileInputOverlay]");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<MobileInput>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);

        _buttons = new[]
        {
            new ActionButton { Label = "E\nInteract", Key = KeyCode.E, NormalizedRect = new Rect(0.86f, 0.58f, 0.10f, 0.14f) },
            new ActionButton { Label = "Ctrl\nLaugh/Crouch", Key = KeyCode.LeftControl, NormalizedRect = new Rect(0.74f, 0.74f, 0.10f, 0.14f) },
            new ActionButton { Label = "Space\nPhone", Key = KeyCode.Space, NormalizedRect = new Rect(0.86f, 0.76f, 0.10f, 0.14f) },
            new ActionButton { Label = "Shift\nRun", Key = KeyCode.LeftShift, NormalizedRect = new Rect(0.74f, 0.58f, 0.10f, 0.14f) },
            new ActionButton { Label = "1", Key = KeyCode.Alpha1, NormalizedRect = new Rect(0.36f, 0.86f, 0.055f, 0.09f) },
            new ActionButton { Label = "2", Key = KeyCode.Alpha2, NormalizedRect = new Rect(0.43f, 0.86f, 0.055f, 0.09f) },
            new ActionButton { Label = "3", Key = KeyCode.Alpha3, NormalizedRect = new Rect(0.50f, 0.86f, 0.055f, 0.09f) },
            new ActionButton { Label = "4", Key = KeyCode.Alpha4, NormalizedRect = new Rect(0.57f, 0.86f, 0.055f, 0.09f) },
            new ActionButton { Label = "ESC", Key = KeyCode.Escape, NormalizedRect = new Rect(0.91f, 0.04f, 0.065f, 0.08f) }
        };
    }

    private void Update()
    {
        _lookDelta = Vector2.zero;

        // Clear single-frame Down/Up buffers at start of frame before polling touches
        HashSet<KeyCode> nextHeld = new HashSet<KeyCode>();

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            // Convert Touch.position (bottom-left 0,0) to GUI space (top-left 0,0)
            Vector2 guiPos = new Vector2(t.position.x, Screen.height - t.position.y);

            // 1. Check if touch is pressing an action button
            bool hitButton = false;
            for (int b = 0; b < _buttons.Length; b++)
            {
                Rect pxRect = ToScreenRect(_buttons[b].NormalizedRect);
                if (pxRect.Contains(guiPos))
                {
                    hitButton = true;
                    if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled)
                    {
                        nextHeld.Add(_buttons[b].Key);
                    }
                    break;
                }
            }

            if (hitButton) continue;

            // 2. Left half of screen = Floating Virtual Joystick
            if (t.phase == TouchPhase.Began)
            {
                if (t.position.x < Screen.width * 0.45f && _leftFingerId == -1)
                {
                    _leftFingerId = t.fingerId;
                    _leftOrigin = guiPos;
                    _leftCurrent = guiPos;
                }
                else if (t.position.x >= Screen.width * 0.45f && _rightFingerId == -1)
                {
                    _rightFingerId = t.fingerId;
                    _rightLastPos = t.position;
                }
            }
            else if (t.fingerId == _leftFingerId)
            {
                if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    _leftCurrent = guiPos;
                    Vector2 offset = Vector2.ClampMagnitude(_leftCurrent - _leftOrigin, StickMaxRadius);
                    _moveAxis = new Vector2(offset.x / StickMaxRadius, -offset.y / StickMaxRadius);

                    // Auto-sprint when thumbstick is pushed to outer edge
                    if (_moveAxis.magnitude >= SprintThreshold)
                    {
                        nextHeld.Add(KeyCode.LeftShift);
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _leftFingerId = -1;
                    _moveAxis = Vector2.zero;
                }
            }
            else if (t.fingerId == _rightFingerId)
            {
                if (t.phase == TouchPhase.Moved)
                {
                    Vector2 delta = t.position - _rightLastPos;
                    _lookDelta = delta * LookSensitivity;
                    _rightLastPos = t.position;
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _rightFingerId = -1;
                    _lookDelta = Vector2.zero;
                }
            }
        }

        // Sync WASD virtual keys with thumbstick direction
        if (_moveAxis.y > 0.25f) nextHeld.Add(KeyCode.W);
        if (_moveAxis.y < -0.25f) nextHeld.Add(KeyCode.S);
        if (_moveAxis.x < -0.25f) nextHeld.Add(KeyCode.A);
        if (_moveAxis.x > 0.25f) nextHeld.Add(KeyCode.D);

        // Compute Down / Held / Up transitions
        _keysDown.Clear();
        _keysUp.Clear();

        foreach (KeyCode k in nextHeld)
        {
            if (!_keysHeld.Contains(k)) _keysDown.Add(k);
        }
        foreach (KeyCode k in _keysHeld)
        {
            if (!nextHeld.Contains(k)) _keysUp.Add(k);
        }

        _keysHeld.Clear();
        foreach (KeyCode k in nextHeld)
        {
            _keysHeld.Add(k);
        }
    }

    // --- Drop-In Replacement API for UnityEngine.Input ---

    public static float GetAxis(string axisName)
    {
        switch (axisName)
        {
            case "Horizontal": return Mathf.Clamp(_moveAxis.x + Input.GetAxis("Horizontal"), -1f, 1f);
            case "Vertical": return Mathf.Clamp(_moveAxis.y + Input.GetAxis("Vertical"), -1f, 1f);
            case "Mouse X": return _lookDelta.x + Input.GetAxis("Mouse X");
            case "Mouse Y": return _lookDelta.y + Input.GetAxis("Mouse Y");
            default: return Input.GetAxis(axisName);
        }
    }

    public static float GetAxisRaw(string axisName) => GetAxis(axisName);

    public static bool GetKey(KeyCode key) => _keysHeld.Contains(key) || Input.GetKey(key);
    public static bool GetKeyDown(KeyCode key) => _keysDown.Contains(key) || Input.GetKeyDown(key);
    public static bool GetKeyUp(KeyCode key) => _keysUp.Contains(key) || Input.GetKeyUp(key);

    // --- Lightweight OnGUI Touch Overlay ---

    private void OnGUI()
    {
        if (_btnStyle == null)
        {
            _btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(Screen.height * 0.022f),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _btnStyle.normal.textColor = new Color(1f, 1f, 1f, 0.9f);
        }

        // Draw action buttons
        GUI.color = new Color(0.15f, 0.15f, 0.2f, 0.55f);
        for (int i = 0; i < _buttons.Length; i++)
        {
            Rect r = ToScreenRect(_buttons[i].NormalizedRect);
            GUI.Box(r, _buttons[i].Label, _btnStyle);
        }

        // Draw floating virtual joystick when active
        if (_leftFingerId != -1)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.35f);
            GUI.Box(new Rect(_leftOrigin.x - StickMaxRadius, _leftOrigin.y - StickMaxRadius, StickMaxRadius * 2f, StickMaxRadius * 2f), "");

            Vector2 clampedKnob = _leftOrigin + Vector2.ClampMagnitude(_leftCurrent - _leftOrigin, StickMaxRadius);
            GUI.color = new Color(1f, 0.5f, 0.75f, 0.75f);
            GUI.Box(new Rect(clampedKnob.x - 35f, clampedKnob.y - 35f, 70f, 70f), "");
        }

        GUI.color = Color.white;
    }

    private static Rect ToScreenRect(Rect norm)
    {
        return new Rect(
            norm.x * Screen.width,
            norm.y * Screen.height,
            norm.width * Screen.width,
            norm.height * Screen.height
        );
    }
}
