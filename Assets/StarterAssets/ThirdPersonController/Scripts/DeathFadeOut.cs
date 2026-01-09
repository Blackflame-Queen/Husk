using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fades out a character's renderers over time, then destroys the GameObject.
/// Intended to be triggered when Health reaches zero (enemy death).
///
/// Usage:
/// - Add this to the same root object that has Health.
/// - Optionally assign specific renderers; if left empty, it will grab all child renderers.
/// - Health will call FadeAndDestroy using its DestroyDelay when DestroyOnDeath is true.
/// </summary>
[DisallowMultipleComponent]
public class DeathFadeOut : MonoBehaviour
{
    [Header("Fade Settings")]
    [Tooltip("Duration of the fade-out (in seconds) at the end of the lifetime.")]
    [SerializeField] private float fadeDuration = 2f;

    [Tooltip("Optional explicit list of renderers to fade. If empty, all child renderers are used.")]
    [SerializeField] private List<Renderer> renderers = new List<Renderer>();

    private bool _isFading;

    private void Awake()
    {
        if (renderers == null || renderers.Count == 0)
        {
            GetComponentsInChildren(true, renderers);
        }
    }

    /// <summary>
    /// Start a fade-out over time, then destroy this GameObject.
    /// totalLifetime is the total time (in seconds) from now until destroy.
    /// The fade will occupy the last fadeDuration seconds of that lifetime.
    /// </summary>
    public void FadeAndDestroy(float totalLifetime)
    {
        if (_isFading) return;
        _isFading = true;
        StartCoroutine(FadeRoutine(totalLifetime));
    }

    private IEnumerator FadeRoutine(float totalLifetime)
    {
        float duration = Mathf.Max(0.01f, fadeDuration);
        float waitTime = Mathf.Max(0f, totalLifetime - duration);

        if (waitTime > 0f)
        {
            yield return new WaitForSeconds(waitTime);
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float alpha = Mathf.Lerp(1f, 0f, t);
            SetAlpha(alpha);
            elapsed += Time.deltaTime;
            yield return null;
        }

        SetAlpha(0f);

        // Final destroy after fade completes.
        Destroy(gameObject);
    }

    private void SetAlpha(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);

        foreach (var r in renderers)
        {
            if (r == null) continue;

            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat == null) continue;

                if (mat.HasProperty("_BaseColor"))
                {
                    Color c = mat.GetColor("_BaseColor");
                    c.a = alpha;
                    mat.SetColor("_BaseColor", c);
                }
                else if (mat.HasProperty("_Color"))
                {
                    Color c = mat.color;
                    c.a = alpha;
                    mat.color = c;
                }
            }
        }
    }
}
