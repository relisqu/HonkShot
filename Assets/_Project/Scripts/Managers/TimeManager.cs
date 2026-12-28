using Scripts.Audio;
using System.Collections;
using UnityEngine;


public enum GameState
{
    Play,
    Slowed,
    Pause
}

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance;
    public float TimeSlow = 0.1f;

    private void Awake()
    {
        Instance = this;
        GameState = GameState.Play;
    }

    private bool _isMenuPaused;
    private bool _itemSelectionPaused;

    public bool IsMenuPaused => _isMenuPaused;
    private bool IsPaused => _isMenuPaused || _itemSelectionPaused || GameState == GameState.Pause;

    public GameState GameState { get; private set; }

    private void ApplyState()
    {
        // Keep music and portal audio playing during item selection.
        if (AudioManager.Instance)
            AudioManager.Instance.TotalMute = _isMenuPaused || GameState == GameState.Pause;
        float scale = GameState == GameState.Slowed ? TimeSlow : 1f;
        Time.timeScale = IsPaused ? 0f : scale;
        if (Time.timeScale > 0f)
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }

    // Menu pause sits on top of the regular state: anything that slows or resumes the game while the
    // menu is open only updates the remembered state, which is applied once the menu closes.
    public void SetMenuPaused(bool value)
    {
        _isMenuPaused = value;
        ApplyState();
    }

    public void SetItemSelectionPaused(bool value)
    {
        _itemSelectionPaused = value;
        ApplyState();
    }

    public void SlowGame(float timeSlow = 0.1f)
    {
        TimeSlow = timeSlow;
        GameState = GameState.Slowed;
        ApplyState();
    }

    public void PauseGame()
    {
        GameState = GameState.Pause;
        ApplyState();
    }

    public void ResumeGame()
    {
        GameState = GameState.Play;
        ApplyState();
    }

    private Coroutine _hitStopRoutine;
    private float _hitStopEndTime;

    // Briefly freezes time on impact; the regular game state is re-applied when it ends.
    // Callers own their cooldown policy (see PlayerHitJuice); a call during a running stop extends it.
    public void HitStop(float duration, float timeScale = 0.02f)
    {
        if (duration <= 0f || IsPaused) return;

        if (_hitStopRoutine != null)
        {
            _hitStopEndTime = Mathf.Max(_hitStopEndTime, Time.unscaledTime + duration);
            return;
        }

        _hitStopEndTime = Time.unscaledTime + duration;
        _hitStopRoutine = StartCoroutine(HitStopRoutine(timeScale));
    }

    private IEnumerator HitStopRoutine(float timeScale)
    {
        Time.timeScale = Mathf.Min(Time.timeScale, timeScale);

        while (Time.unscaledTime < _hitStopEndTime && !IsPaused)
            yield return null;

        _hitStopRoutine = null;
        ApplyState();
    }

    private void OnDisable()
    {
        if (_hitStopRoutine == null) return;

        StopCoroutine(_hitStopRoutine);
        _hitStopRoutine = null;
        ApplyState();
    }

    void Update()
    {
        if (_itemSelectionPaused) return;
        if (Input.GetKeyDown(KeyCode.P))
        {
            if (GameState == GameState.Pause)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        if (Input.GetKeyDown(KeyCode.K))
        {
            if (GameState == GameState.Play)
            {
                SlowGame();
            }
            else if (GameState == GameState.Slowed)
            {
                ResumeGame();
            }
        }
    }
}
