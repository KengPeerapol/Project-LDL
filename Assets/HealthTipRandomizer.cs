using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HealthTipRandomizer : MonoBehaviour
{
    [System.Serializable]
    public class HealthTipItem
    {
        [Tooltip("รูปไอคอนประกอบเกร็ดความรู้")]
        public Sprite iconSprite;

        [TextArea(2, 4)]
        [Tooltip("ข้อความเกร็ดความรู้")]
        public string tipText;
    }

    [Header("UI References")]
    [Tooltip("Image Component ของ Icon Health")]
    public Image iconDisplay;

    [Tooltip("TextMeshPro Component ของ Icon Health Text")]
    public TMP_Text tipTextDisplay;

    [Tooltip("CanvasGroup เฉพาะกลุ่ม Icon + Text (ใส่หรือไม่ใส่ก็ได้)")]
    public CanvasGroup contentCanvasGroup;

    [Header("Tip Data List")]
    public List<HealthTipItem> tipList = new List<HealthTipItem>();

    [Header("Animation Settings")]
    [Tooltip("ระยะเวลาค้างแสดงผล (วินาที)")]
    public float changeInterval = 5.0f;

    [Tooltip("ระยะเวลาการ Fade In / Fade Out (วินาที)")]
    public float fadeDuration = 0.4f;

    private Coroutine loopCoroutine;
    private int lastIndex = -1;

    private void OnEnable()
    {
        if (loopCoroutine != null) StopCoroutine(loopCoroutine);
        loopCoroutine = StartCoroutine(ChangeTipWithFadeRoutine());
    }

    private void OnDisable()
    {
        if (loopCoroutine != null) StopCoroutine(loopCoroutine);
    }

    private IEnumerator ChangeTipWithFadeRoutine()
    {
        if (tipList == null || tipList.Count == 0) yield break;

        DisplayRandomTip();
        SetContentAlpha(1f);

        while (true)
        {
            // ⭐ ใช้ WaitForSecondsRealtime เพื่อให้นับเวลาต่อได้แม้ Time.timeScale = 0
            yield return new WaitForSecondsRealtime(changeInterval);

            // 1. Fade Out (1 -> 0)
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                // ⭐ ใช้ unscaledDeltaTime ป้องกันค้างตอน Pause
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                SetContentAlpha(alpha);
                yield return null;
            }
            SetContentAlpha(0f);

            // 2. สลับข้อความและรูปขณะจอมืด
            DisplayRandomTip();

            // 3. Fade In (0 -> 1)
            elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                SetContentAlpha(alpha);
                yield return null;
            }
            SetContentAlpha(1f);
        }
    }

    private void SetContentAlpha(float alpha)
    {
        if (contentCanvasGroup != null)
        {
            contentCanvasGroup.alpha = alpha;
            return;
        }

        if (iconDisplay != null)
        {
            Color c = iconDisplay.color;
            c.a = alpha;
            iconDisplay.color = c;
        }

        if (tipTextDisplay != null)
        {
            Color c = tipTextDisplay.color;
            c.a = alpha;
            tipTextDisplay.color = c;
        }
    }

    private void DisplayRandomTip()
    {
        if (tipList.Count == 0) return;

        int randomIndex = Random.Range(0, tipList.Count);

        if (tipList.Count > 1)
        {
            while (randomIndex == lastIndex)
            {
                randomIndex = Random.Range(0, tipList.Count);
            }
        }

        lastIndex = randomIndex;
        HealthTipItem selectedTip = tipList[randomIndex];

        if (iconDisplay != null && selectedTip.iconSprite != null)
        {
            iconDisplay.sprite = selectedTip.iconSprite;
        }

        if (tipTextDisplay != null)
        {
            tipTextDisplay.text = selectedTip.tipText;
        }
    }
}