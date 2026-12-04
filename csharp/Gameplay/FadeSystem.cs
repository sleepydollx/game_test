public class FadeSystem : MonoBehaviour
{
    public static FadeSystem Instance { get; private set; }
    public UnityEngine.UI.Image fadeImage;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (fadeImage != null) SetAlpha(0f);
    }

    public void FadeOut(float duration) => StartCoroutine(Fade(0f, 1f, duration));
    public void FadeIn(float duration)  => StartCoroutine(Fade(1f, 0f, duration));

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        SetAlpha(from);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(to);
    }

    void SetAlpha(float a)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }
}