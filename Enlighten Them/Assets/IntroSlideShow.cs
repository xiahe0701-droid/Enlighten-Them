using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroSlideshow : MonoBehaviour
{
    [Serializable]
    private class Slide
    {
        public Sprite artwork;
        [TextArea] public string subtitle;
        [Min(0f)] public float holdSeconds = 3f;
    }

    [SerializeField] private Image artwork;
    [SerializeField] private TMP_Text subtitle;
    [SerializeField] private CanvasGroup card;
    [SerializeField] private Button skipButton;
    [SerializeField] private Button startButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Slide[] slides;
    [SerializeField] private string nextScene = "Demo";
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private Slider loadingSlider;

    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.5f;
    [SerializeField, Min(1f)] private float endZoom = 1.06f;

    private int slideIndex;
    private float elapsed;
    private bool showingMenu;
    private bool leaving;
    private Vector3 artworkBaseScale;

    private void Start()
    {
        artworkBaseScale = artwork.rectTransform.localScale;
        if (slides == null || slides.Length <= 1)
        {
            ShowMenu();
            return;
        }

        SetMenuButtons(false);
        ShowSlide();
    }

    private void Update()
    {
        if (showingMenu || leaving)
            return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Skip();
            return;
        }

        float duration = slides[slideIndex].holdSeconds + 2f * fadeSeconds;
        elapsed += Time.unscaledDeltaTime;

        if (elapsed >= duration)
        {
            slideIndex++;
            if (slideIndex == slides.Length - 1)
            {
                ShowMenu();
                return;
            }

            ShowSlide();
            return;
        }

        float fadeIn = elapsed / fadeSeconds;
        float fadeOut = (duration - elapsed) / fadeSeconds;
        card.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));

        float zoom = Mathf.Lerp(1f, endZoom, elapsed / duration);
        artwork.rectTransform.localScale = Vector3.Scale(
            artworkBaseScale, new Vector3(zoom, zoom, 1f));
    }

    private void ShowSlide()
    {
        Slide slide = slides[slideIndex];
        elapsed = 0f;
        artwork.sprite = slide.artwork;
        artwork.rectTransform.localScale = artworkBaseScale;
        subtitle.text = slide.subtitle;
        card.alpha = 0f;
    }

    public void Skip()
    {
        if (showingMenu || leaving)
            return;

        ShowMenu();
    }

    private void ShowMenu()
    {
        showingMenu = true;
        if (slides != null && slides.Length > 0)
        {
            slideIndex = slides.Length - 1;
            ShowSlide();
        }

        card.alpha = 1f;
        SetMenuButtons(true);
    }

    private void SetMenuButtons(bool menuVisible)
    {
        if (skipButton != null)
            skipButton.gameObject.SetActive(!menuVisible);

        if (startButton != null)
            startButton.gameObject.SetActive(menuVisible);

        if (exitButton != null)
            exitButton.gameObject.SetActive(menuVisible);
    }

    private IEnumerator LoadGame()
    {
        loadingSlider.SetValueWithoutNotify(0f);
        loadingPanel.SetActive(true);
        yield return null; // 先让加载界面显示一帧

        AsyncOperation load = SceneManager.LoadSceneAsync(nextScene);
        load.allowSceneActivation = false;

        while (load.progress < 0.9f)
        {
            loadingSlider.SetValueWithoutNotify(load.progress / 0.9f);
            yield return null;
        }

        loadingSlider.SetValueWithoutNotify(1f);
        yield return null; // 让满格显示一帧
        load.allowSceneActivation = true;
    }

    public void StartGame()
    {
        if (!showingMenu || leaving)
            return;

        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"Add '{nextScene}' to Scenes In Build.", this);
            return;
        }

        leaving = true;
        if (startButton != null)
            startButton.interactable = false;
        if (exitButton != null)
            exitButton.interactable = false;
        StartCoroutine(LoadGame());
    }

    public void ExitGame()
    {
        if (!showingMenu || leaving)
            return;

        leaving = true;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
