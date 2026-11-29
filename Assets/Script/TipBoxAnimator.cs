using System.Collections;
using UnityEngine;
using TMPro;

public class TipBoxAnimator : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("RectTransform ของ TIP BOX")]
    public RectTransform tipBoxRect;

    [Tooltip("ข้อความ Text (TMP) ด้านใน TIP BOX")]
    public TMP_Text tipText;

    [Header("Tip Content List")]
    [TextArea(2, 4)]
    public string[] tipList = new string[]
    {
        "เกร็ดความรู้ : LDL คือไขมันเลว สะสมตามผนังหลอดเลือด ทำให้หลอดเลือดตีบ",
        "เกร็ดความรู้ : ของทอด ของมัน และเบเกอรี่ มีไขมันทรานส์สูง เพิ่ม LDL",
        "เกร็ดความรู้ : ผัก ผลไม้ และธัญพืชมีไฟเบอร์สูง ช่วยดักจับ LDL ได้ดี",
        "เกร็ดความรู้ : การออกกำลังกายช่วยเพิ่ม HDL มาเก็บกวาด LDL ออกจากเลือด",
        "เกร็ดความรู้ : ระดับ LDL ที่เหมาะสมสำหรับคนทั่วไปควรต่ำกว่า 100 mg/dL"
    };

    [Header("Animation Timings")]
    [Tooltip("ระยะเวลาการยืดขยายกล่อง (วินาที)")]
    public float expandDuration = 0.4f;

    [Tooltip("ระยะเวลาการหดซ่อนกล่อง (วินาที)")]
    public float collapseDuration = 0.3f;

    [Tooltip("ความเร็วในการพิมพ์ต่อ 1 ตัวอักษร (วินาที)")]
    public float typewriterSpeed = 0.03f;

    [Tooltip("ระยะเวลาค้างข้อความให้อ่าน (วินาที) ก่อนเริ่มหดกล่อง")]
    public float displayDuration = 3.5f;

    [Tooltip("ระยะเวลาพักตอนกล่องหดสุด (วินาที) ก่อนจะเริ่มยืดข้อความใหม่")]
    public float pauseBetweenTips = 0.4f;

    [Tooltip("ความล่าช้าก่อนเริ่มเล่นครั้งแรกสุด (วินาที)")]
    public float startDelay = 0.2f;

    private Vector2 targetSize;
    private int currentTipIndex = 0;

    private void Awake()
    {
        if (tipBoxRect == null) tipBoxRect = GetComponent<RectTransform>();

        if (tipBoxRect != null)
        {
            targetSize = tipBoxRect.sizeDelta;
            tipBoxRect.sizeDelta = new Vector2(0, targetSize.y);
        }

        if (tipText != null)
        {
            tipText.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        StartCoroutine(PlayTipLoopRoutine());
    }

    private IEnumerator PlayTipLoopRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        if (tipText == null || tipList.Length == 0) yield break;

        while (true)
        {
            // ----------------------------------------------------
            // ขั้นตอนที่ 1: ยืดขยายกล่อง TIP BOX จากความกว้าง 0
            // ----------------------------------------------------
            float elapsed = 0f;
            Vector2 initialSize = new Vector2(0, targetSize.y);

            while (elapsed < expandDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / expandDuration;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (tipBoxRect != null)
                {
                    tipBoxRect.sizeDelta = Vector2.Lerp(initialSize, targetSize, smoothT);
                }
                yield return null;
            }

            if (tipBoxRect != null) tipBoxRect.sizeDelta = targetSize;

            // ----------------------------------------------------
            // ขั้นตอนที่ 2: พิมพ์ข้อความทีละตัวอักษร (Typewriter)
            // ----------------------------------------------------
            tipText.text = tipList[currentTipIndex];
            tipText.gameObject.SetActive(true);
            tipText.ForceMeshUpdate();

            int totalVisibleCharacters = tipText.textInfo.characterCount;
            tipText.maxVisibleCharacters = 0;

            for (int i = 0; i <= totalVisibleCharacters; i++)
            {
                tipText.maxVisibleCharacters = i;
                yield return new WaitForSeconds(typewriterSpeed);
            }

            // ----------------------------------------------------
            // ขั้นตอนที่ 3: ค้างข้อความให้อ่านตามเวลาที่ตั้งไว้
            // ----------------------------------------------------
            yield return new WaitForSeconds(displayDuration);

            // ----------------------------------------------------
            // ขั้นตอนที่ 4: ซ่อนข้อความ แล้วหดกล่องกลับไปที่ความกว้าง 0
            // ----------------------------------------------------
            tipText.gameObject.SetActive(false);
            tipText.maxVisibleCharacters = 0;

            elapsed = 0f;
            Vector2 currentBoxSize = tipBoxRect.sizeDelta;

            while (elapsed < collapseDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / collapseDuration;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                if (tipBoxRect != null)
                {
                    tipBoxRect.sizeDelta = Vector2.Lerp(currentBoxSize, initialSize, smoothT);
                }
                yield return null;
            }

            if (tipBoxRect != null) tipBoxRect.sizeDelta = initialSize;

            // ----------------------------------------------------
            // ขั้นตอนที่ 5: พักสั้นๆ ก่อนเปลี่ยนข้อความและยืดรอบใหม่
            // ----------------------------------------------------
            yield return new WaitForSeconds(pauseBetweenTips);

            currentTipIndex = (currentTipIndex + 1) % tipList.Length;
        }
    }
}