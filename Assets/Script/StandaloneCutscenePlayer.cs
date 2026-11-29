using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class StandaloneCutscenePlayer : MonoBehaviour
{
    [Header("Video & UI References")]
    [Tooltip("คอมโพเนนต์ VideoPlayer ในฉาก")]
    public VideoPlayer videoPlayer;

    [Tooltip("RawImage สำหรับแสดงภาพวิดีโอเต็มหน้าจอ")]
    public RawImage rawImageDisplay;

    [Tooltip("CanvasGroup ของแผ่น UI สีดำสำหรับทำ Fade (ปล่อยว่างได้ ถ้าไม่มีจะย้อมสี RawImage แทน)")]
    public CanvasGroup fadeOverlay;

    [Tooltip("ปุ่ม Skip สำหรับกดข้ามคัทซีน")]
    public Button skipButton;

    [Header("Next Scene Settings")]
    [Tooltip("ชื่อ Scene เกมเพลย์ที่จะโหลดต่อหลังจากวิดีโอจบ")]
    public string targetSceneName = "Level 1";

    [Header("Fade Settings")]
    [Tooltip("ระยะเวลาค่อยๆ มืดลง (Fade Out) ก่อนเปลี่ยนฉาก (วินาที)")]
    public float fadeDuration = 1.0f;

    private bool isSkipping = false;
    private bool isFading = false;

    private void Start()
    {
        if (skipButton != null)
        {
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(SkipCutscene);
        }

        // หากมี Fade Overlay ให้ซ่อนไว้ก่อน (Alpha = 0)
        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
        }

        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached += OnVideoEnd;
            StartCoroutine(PrepareAndPlayVideo());
        }
        else
        {
            Debug.LogWarning("[Cutscene] ไม่พบ VideoPlayer ข้ามไป Scene ถัดไปทันที");
            LoadNextScene();
        }
    }

    private void Update()
    {
        // ใช้ New Input System รองรับ Spacebar หรือ Esc สำหรับข้ามคัทซีน
        if (!isSkipping && !isFading && Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                SkipCutscene();
            }
        }
    }

    private IEnumerator PrepareAndPlayVideo()
    {
        videoPlayer.playOnAwake = false;
        videoPlayer.Stop();

        // สร้าง Render Texture สำหรับแสดงวิดีโอ
        if (videoPlayer.targetTexture == null)
        {
            RenderTexture rt = new RenderTexture(1920, 1080, 16);
            videoPlayer.targetTexture = rt;
        }

        if (rawImageDisplay != null)
        {
            rawImageDisplay.texture = videoPlayer.targetTexture;
            rawImageDisplay.color = Color.white;
        }

        videoPlayer.Prepare();
        while (!videoPlayer.isPrepared)
        {
            yield return null;
        }

        videoPlayer.Play();
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        if (!isSkipping && !isFading)
        {
            StartCoroutine(FadeOutAndLoadRoutine());
        }
    }

    public void SkipCutscene()
    {
        if (isSkipping || isFading) return;
        isSkipping = true;

        StartCoroutine(FadeOutAndLoadRoutine());
    }

    private IEnumerator FadeOutAndLoadRoutine()
    {
        isFading = true;

        if (skipButton != null)
        {
            skipButton.interactable = false;
        }

        float elapsed = 0f;

        // ค่อยๆ คลุมจอดำ
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeDuration);

            // 1. ถ้าสร้าง CanvasGroup แผ่นดำไว้ ให้ปรับ Alpha จาก 0 -> 1
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = t;
            }
            // 2. ถ้าไม่ได้ใส่ Overlay ให้ย้อมสี RawImage เป็นสีดำโดยตรง
            else if (rawImageDisplay != null)
            {
                rawImageDisplay.color = Color.Lerp(Color.white, Color.black, t);
            }

            yield return null;
        }

        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }

        LoadNextScene();
    }

    private void LoadNextScene()
    {
        if (!string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
        else
        {
            Debug.LogError("[Cutscene] ยังไม่ได้ตั้งชื่อ targetSceneName!");
        }
    }
}