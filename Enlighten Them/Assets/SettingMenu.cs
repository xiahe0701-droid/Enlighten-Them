using UnityEngine;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject settingPanel;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            OpenSettings();
    }

    public void OpenSettings()
    {
        settingPanel.SetActive(true);
    }
}