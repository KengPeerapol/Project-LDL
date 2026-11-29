using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PatientDetailPanel : MonoBehaviour
{
    [System.Serializable]
    public class HabitItem
    {
        public string habitName = "กินของทอด";
        public Sprite habitIcon;
    }

    [System.Serializable]
    public class HabitSlotUI
    {
        [Tooltip("ตัว GameObject ของไอคอน/ข้อความช่องนั้นๆ (ใช้เปิด/ปิด)")]
        public GameObject slotRoot;
        public Image iconImage;
        public TextMeshProUGUI labelText;
    }

    [System.Serializable]
    public class PatientProfileData
    {
        [Header("--- ข้อมูลส่วนตัว ---")]
        public Sprite avatarSprite;
        public string name = "ชื่อ นามสกุล";
        public int age = 45;
        public string gender = "ชาย";
        public string job = "หัวหน้าทีมขาย";
        public float weightKg = 65f;

        [Header("--- พฤติกรรมเสี่ยง / ดี (ข้อความสรุป) ---")]
        [TextArea(2, 4)]
        public string riskBehaviorsText = "กินของทอด";
        [TextArea(2, 4)]
        public string goodBehaviorsText = "ออกกำลังกาย";

        [Header("--- ระดับความเสี่ยง LDL ---")]
        [Range(0f, 1f)]
        public float ldlFillAmount = 0.85f;
        public string ldlText = "เสี่ยง 85%";
        public Color ldlBarColor = new Color(1f, 0.35f, 0.2f);

        [Header("--- รายการการกิน (Eating) ---")]
        public List<HabitItem> eatingHabits = new List<HabitItem>();

        [Header("--- รายการการใช้ชีวิต (Lifestyle) ---")]
        public List<HabitItem> lifestyleHabits = new List<HabitItem>();
    }

    [Header("================ Profile UI References ================")]
    public Image avatarImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI ageText;
    public TextMeshProUGUI genderText;
    public TextMeshProUGUI jobText;
    public TextMeshProUGUI weightText;

    [Header("================ Risk & Good UI References ================")]
    public TextMeshProUGUI riskText;
    public TextMeshProUGUI goodText;

    [Header("================ LDL Risk UI References ================")]
    public Image ldlFillImage;
    public TextMeshProUGUI ldlValueText;

    [Header("================ Eating UI Slots (การกิน) ================")]
    public List<HabitSlotUI> eatingSlots = new List<HabitSlotUI>();

    [Header("================ Lifestyle UI Slots (การใช้ชีวิต) ================")]
    public List<HabitSlotUI> lifestyleSlots = new List<HabitSlotUI>();

    [Header("================ Data Source ================")]
    public PatientProfileData patientData;

    private void Start()
    {
        DisplayPatientData(patientData);
    }

    public void DisplayPatientData(PatientProfileData data)
    {
        if (data == null) return;
        patientData = data;

        // 1. อัปเดตข้อมูลส่วนตัว
        if (avatarImage != null)
        {
            avatarImage.sprite = data.avatarSprite;
            avatarImage.enabled = (data.avatarSprite != null);
        }

        if (nameText != null) nameText.text = data.name;
        if (ageText != null) ageText.text = $"อายุ : {data.age} ปี";
        if (genderText != null) genderText.text = $"เพศ : {data.gender}";
        if (jobText != null) jobText.text = $"อาชีพ : {data.job}";
        if (weightText != null) weightText.text = $"น้ำหนัก : {data.weightKg} กิโลกรัม";

        // 2. อัปเดตสรุปพฤติกรรมเสี่ยงและดี
        if (riskText != null) riskText.text = data.riskBehaviorsText;
        if (goodText != null) goodText.text = data.goodBehaviorsText;

        // 3. อัปเดตหลอดความเสี่ยง LDL
        if (ldlFillImage != null)
        {
            ldlFillImage.fillAmount = Mathf.Clamp01(data.ldlFillAmount);
            ldlFillImage.color = data.ldlBarColor;
        }

        if (ldlValueText != null)
        {
            ldlValueText.text = data.ldlText;
        }

        // 4. อัปเดตหมวดการกิน
        UpdateHabitSlots(data.eatingHabits, eatingSlots);

        // 5. อัปเดตหมวดการใช้ชีวิต
        UpdateHabitSlots(data.lifestyleHabits, lifestyleSlots);
    }

    private void UpdateHabitSlots(List<HabitItem> items, List<HabitSlotUI> slots)
    {
        if (slots == null) return;

        for (int i = 0; i < slots.Count; i++)
        {
            HabitSlotUI slot = slots[i];
            if (slot == null) continue;

            if (items != null && i < items.Count)
            {
                if (slot.slotRoot != null) slot.slotRoot.SetActive(true);

                if (slot.iconImage != null)
                {
                    slot.iconImage.sprite = items[i].habitIcon;
                    slot.iconImage.enabled = (items[i].habitIcon != null);
                }

                if (slot.labelText != null)
                {
                    slot.labelText.text = items[i].habitName;
                }
            }
            else
            {
                if (slot.slotRoot != null) slot.slotRoot.SetActive(false);
            }
        }
    }
}