using System;
using UnityEngine;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ScreenShot : MonoBehaviour
{
    [SerializeField] private string gamename = "goodgame";
    [SerializeField] private RawImage showimage;
    private byte[] currenttexture;
    private string currentfilepath;
    
    [SerializeField] private GameObject screenshotPanel;
    [SerializeField] private GameObject capturePanel;
    [SerializeField] private GameObject saveImagePanel;
    
    public string screenshotname()
    {
        return string.Format("{0}_{1}.png", gamename,System.DateTime.Now.ToString("yyyyMMddHHmmssfff"));
    }

    public void Capture()
    {
        StartCoroutine(TakeScreenshotShare()); 
    }

    private IEnumerator TakeScreenshotShare()
    {
        HideUiforCapture();
        yield return new WaitForEndOfFrame();
        Texture2D screenShot = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        screenShot.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        screenShot.Apply();
        currentfilepath = Path.Combine(Application.temporaryCachePath, "share_imp.png");
        currenttexture = screenShot.EncodeToPNG();
        File.WriteAllBytes(currentfilepath, currenttexture);
        ShowImage();
        ShowUiforCapture();
        Destroy(screenShot);
    }

    private void HideUiforCapture()
    {
        capturePanel.SetActive(false);
    }

    private void ShowUiforCapture()
    {
        capturePanel.SetActive(true);
    }

    public void ShareImage()
    {
        new NativeShare().AddFile(currentfilepath).SetSubject("Subject goes here").SetText("test").SetCallback((result,shareTarget) => Debug.Log($"share result" +
            $"{result}, select app {shareTarget}")).Share();
    }

    public void ShowImage()
    {
        Texture2D texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        texture.LoadImage(currenttexture);
        showimage.material.mainTexture = texture;
        screenshotPanel.SetActive(true);
    }

    public async void SaveToGallery()
    {
        NativeGallery.Permission permission = await NativeGallery.RequestPermissionAsync(
            NativeGallery.PermissionType.Write, 
            NativeGallery.MediaType.Image);
        Debug.Log(permission);

        if (permission != NativeGallery.Permission.Granted)
        {
            return;
        }

        NativeGallery.SaveImageToGallery(currentfilepath, gamename, screenshotname(),
            (success, path) =>
            {
                Debug.Log("Media save result{success} {path}");
                if (success)
                {
                    saveImagePanel.SetActive(true);
                }
            });
    }
}
