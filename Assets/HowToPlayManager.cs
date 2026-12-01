using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class HowToPlayManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Panel หน้าต่างวิธีเล่น (HowToPlay)")]
    public GameObject howToPlayPanel;

    [Tooltip("ข้อความ TextMeshPro 'กดปุ่มอะไรก็ได้เพื่อเล่น'")]
    public TextMeshProUGUI pressAnyKeyText;

    [Tooltip("Image สีดำที่มี CanvasGroup สำหรับทำ Fade (วางไว้ล่างสุดของ Canvas)")]
    public CanvasGroup fadeOverlay;

    [Header("Blink Settings")]
    public float blinkSpeed = 2.5f;
    public float minAlpha = 0.15f;
    public float maxAlpha = 1.0f;

    [Header("Fade Settings")]
    public float fadeDuration = 0.4f;

    private bool isStartingGame = false;
    private float inputEnableTime;
    private AudioManger audioManager;

    private void Awake()
    {
        // ล็อกสถานะเกมและหยุดเวลาทันทีตั้งแต่เฟรมแรกสุด
        GameState.isGameStarted = false;
        Time.timeScale = 0f;
    }

    private void Start()
    {
        // หน่วงเวลา 0.3 วินาที ป้องกันการกดปุ่มค้างจากฉากก่อนหน้า
        inputEnableTime = Time.unscaledTime + 0.3f;

        // สั่งหยุดเพลงฉากต่อสู้ชั่วคราว
        GameObject audioObj = GameObject.FindGameObjectWithTag("Audio");
        if (audioObj != null)
        {
            audioManager = audioObj.GetComponent<AudioManger>();
        }

        if (audioManager != null)
        {
            audioManager.PauseMusic();
            audioManager.ForceStopAlert();
        }

        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }
    }

    private void Update()
    {
        if (isStartingGame || Time.unscaledTime < inputEnableTime) return;

        BlinkText();

        if (DetectAnyInput())
        {
            StartCoroutine(StartGameRoutine());
        }
    }

    private void BlinkText()
    {
        if (pressAnyKeyText == null) return;
        float t = Mathf.PingPong(Time.unscaledTime * blinkSpeed, 1.0f);
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, t);
        Color c = pressAnyKeyText.color;
        c.a = alpha;
        pressAnyKeyText.color = c;
    }

    private bool DetectAnyInput()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) return true;
        if (Input.anyKeyDown) return true;
        return false;
    }

    private IEnumerator StartGameRoutine()
    {
        isStartingGame = true;

        // 1. Fade Out (มืดลงเป็นสีดำ)
        if (fadeOverlay != null)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                fadeOverlay.blocksRaycasts = true;
                yield return null;
            }
            fadeOverlay.alpha = 1f;
        }

        // 2. ปิดหน้าต่างวิธีเล่นขณะจอดำ
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);

        // 3. ปลดล็อกเวลา และแจ้งทุกระบบในเกมว่าเริ่มเกมได้!
        Time.timeScale = 1f;
        GameState.isGameStarted = true;

        // 4. เล่นเพลงประกอบต่อ
        if (audioManager != null)
        {
            audioManager.ResumeMusic();
        }

        // 5. Fade In (สว่างกลับมาเห็นฉาก)
        if (fadeOverlay != null)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                fadeOverlay.alpha = Mathf.Clamp01(1f - (elapsed / fadeDuration));
                yield return null;
            }
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        // 6. ทำลายตัวเองทิ้งถาวร ป้องกันปัญหาเด้งซ้ำกลางเกม
        Destroy(gameObject);
    }
}