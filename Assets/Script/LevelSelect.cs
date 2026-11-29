using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelSelect : MonoBehaviour
{
    [Header("Level Buttons")]
    public Button level1Button;
    public Button level2Button;
    public Button level3Button;

    [Header("Patient Detail Window (Panel 2)")]
    [Tooltip("ลาก GameObject ของ Panel 2 หรือสคริปต์ PatientDetailPanel มาใส่ช่องนี้")]
    public PatientDetailPanel patientDetailPanel;

    private void Start()
    {
        // 1. ปุ่มด่าน 1 เปิดให้กดได้ปกติ
        if (level1Button != null)
        {
            level1Button.onClick.RemoveAllListeners();
            level1Button.onClick.AddListener(OnLevel1Clicked);
            level1Button.interactable = true;
        }

        // 2. ล็อกด่าน 2 และ ด่าน 3 ไม่ให้กดได้ (ปุ่มจะเป็นสีเทา กดไม่ได้)
        if (level2Button != null)
        {
            level2Button.interactable = false;
        }

        if (level3Button != null)
        {
            level3Button.interactable = false;
        }
    }

    public void OnLevel1Clicked()
    {
        if (patientDetailPanel != null)
        {
            patientDetailPanel.gameObject.SetActive(true);
        }
        else
        {
            LoadLevel("Level 1");
        }
    }

    public void LoadLevel(string levelName)
    {
        SceneManager.LoadScene(levelName);
    }

    public void GoToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey("ReachedLevel");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}