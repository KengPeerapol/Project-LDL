using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
using TMPro;

public class GameScoreManager : MonoBehaviour
{
    public static GameScoreManager Instance { get; private set; }

    [Header("Score Settings (ตั้งค่าคะแนน)")]
    public int targetScore = 100;
    public int currentScore = 0;

    [Header("Point Bar Stepping Settings (การเพิ่มทีละขั้น)")]
    public bool snapToSteps = true;
    [Range(1, 50)] public int stepPercent = 20;

    [Header("References (ตัวละครและเส้นชัย)")]
    public Transform player;
    public Transform finishLine;

    [Header("--- UI Point Bar (หลอดคะแนนใต้ตัว Player) ---")]
    public TextMeshProUGUI scoreText;
    public Color scorePendingColor = Color.white;
    public Color scoreCompletedColor = Color.green;
    public Slider scoreSlider;
    public Image scoreBarFill;
    public SpriteRenderer playerLdlBarSprite;

    [Header("--- UI Distance Bar (หลอดระยะทางบนกลางจอ) ---")]
    public TextMeshProUGUI distanceText;
    public Slider distanceSlider;

    [Header("--- End Level Cutscene (คัทซีนจบด่าน) ---")]
    [Tooltip("Panel หน้าต่างวิดีโอคัทซีนจบด่าน")]
    public GameObject endCutscenePanel;
    [Tooltip("VideoPlayer สำหรับเล่นคลิปจบด่าน")]
    public VideoPlayer endVideoPlayer;
    [Tooltip("RawImage สำหรับแสดงภาพวิดีโอ")]
    public RawImage endRawImage;
    [Tooltip("ปุ่มกด SKIP ข้ามวิดีโอ")]
    public Button endSkipButton;

    private float initialDistance = 0f;
    private bool isGameEnded = false;
    private bool hasPlayedTargetSound = false;
    private AudioManger audioManager;
    private int lastDisplayedDistance = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        GameObject audioObj = GameObject.FindGameObjectWithTag("Audio");
        if (audioObj != null)
        {
            audioManager = audioObj.GetComponent<AudioManger>();
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        if (finishLine == null)
        {
            FinishLine fl = Object.FindAnyObjectByType<FinishLine>();
            if (fl != null) finishLine = fl.transform;
        }

        if (player != null && finishLine != null)
        {
            initialDistance = Mathf.Abs(finishLine.position.x - player.position.x);
        }

        // ปิด Panel คัทซีนจบด่านไว้ก่อนในตอนเริ่ม
        if (endCutscenePanel != null)
        {
            endCutscenePanel.SetActive(false);
        }

        UpdateScoreUI();
    }

    private void Update()
    {
        if (isGameEnded) return;
        UpdateDistanceUI();
    }

    private void UpdateDistanceUI()
    {
        if (player == null || finishLine == null) return;

        float remainingDistance = finishLine.position.x - player.position.x;
        if (remainingDistance < 0f) remainingDistance = 0f;

        int currentDistanceMeter = Mathf.FloorToInt(remainingDistance);

        if (distanceText != null && currentDistanceMeter != lastDisplayedDistance)
        {
            lastDisplayedDistance = currentDistanceMeter;
            distanceText.text = $"Distance: {currentDistanceMeter}m";
        }

        if (distanceSlider != null && initialDistance > 0f)
        {
            float progress = 1f - (remainingDistance / initialDistance);
            distanceSlider.value = Mathf.Clamp01(progress);
        }
    }

    public void AddScore(int amount)
    {
        if (isGameEnded) return;
        currentScore += amount;
        UpdateScoreUI();

        if (currentScore >= targetScore && !hasPlayedTargetSound)
        {
            hasPlayedTargetSound = true;
            if (audioManager != null && audioManager.ScoreReached != null)
            {
                audioManager.PlaySFX(audioManager.ScoreReached);
            }
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {currentScore} / {targetScore}";
            scoreText.color = (currentScore >= targetScore) ? scoreCompletedColor : scorePendingColor;
        }

        int percent = (targetScore > 0) ? (currentScore * 100) / targetScore : 0;

        if (snapToSteps && stepPercent > 0)
        {
            percent = (percent / stepPercent) * stepPercent;
        }

        float scoreProgress = Mathf.Clamp01(percent / 100f);

        if (scoreSlider != null) scoreSlider.value = scoreProgress;
        if (scoreBarFill != null) scoreBarFill.fillAmount = scoreProgress;
    }

    public void CheckFinishLine(PlayerControllerTest playerController)
    {
        if (isGameEnded) return;
        isGameEnded = true;

        if (distanceText != null) distanceText.text = "Distance: 0m";
        if (distanceSlider != null) distanceSlider.value = 1f;

        StartCoroutine(FinishSequenceRoutine(playerController));
    }

    private IEnumerator FinishSequenceRoutine(PlayerControllerTest playerController)
    {
        if (playerController != null)
        {
            playerController.TriggerWinDash();
        }

        yield return new WaitForSeconds(0.8f);

        // 1. บันทึกการปลดล็อกด่าน 2
        PlayerPrefs.SetInt("ReachedLevel", 2);
        PlayerPrefs.Save();

        // 2. หากมี Cutscene จบด่าน ให้เล่นวิดีโอก่อน
        if (endCutscenePanel != null && endVideoPlayer != null)
        {
            yield return StartCoroutine(PlayEndCutsceneRoutine());
        }

        // 3. เมื่อคัทซีนเล่นจบ (หรือไม่มีคัทซีน) ให้เปิด StarResultPanel ทันที
        if (StarResultManager.Instance != null)
        {
            StarResultManager.Instance.ShowResult(reachedFinishLine: true);
        }
    }

    private IEnumerator PlayEndCutsceneRoutine()
    {
        bool isSkipped = false;

        // สั่งหยุดเพลงฉากต่อสู้ชั่วคราว
        if (audioManager != null)
        {
            audioManager.StopMusic();
        }

        // เปิด Panel คัทซีน
        endCutscenePanel.SetActive(true);

        // ผูก Event ปุ่ม Skip
        if (endSkipButton != null)
        {
            endSkipButton.onClick.RemoveAllListeners();
            endSkipButton.onClick.AddListener(() => { isSkipped = true; });
        }

        // เตรียมความพร้อมวิดีโอ
        endVideoPlayer.playOnAwake = false;
        endVideoPlayer.Stop();
        endVideoPlayer.time = 0;

        if (endVideoPlayer.targetTexture == null)
        {
            RenderTexture rt = new RenderTexture(1920, 1080, 16);
            endVideoPlayer.targetTexture = rt;
        }

        if (endRawImage != null)
        {
            endRawImage.texture = endVideoPlayer.targetTexture;
            endRawImage.color = Color.white;
        }

        endVideoPlayer.Prepare();
        while (!endVideoPlayer.isPrepared)
        {
            yield return null;
        }

        endVideoPlayer.Play();

        // รอจนกว่าวิดีโอจะจบ หรือผู้เล่นกด SKIP
        while (endVideoPlayer.isPlaying && !isSkipped)
        {
            yield return null;
        }

        if (endVideoPlayer.isPlaying)
        {
            endVideoPlayer.Stop();
        }

        // ปิด Panel คัทซีน
        endCutscenePanel.SetActive(false);
    }
}