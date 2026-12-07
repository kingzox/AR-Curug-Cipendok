using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animator UI ringan tanpa dependensi pihak ketiga (DOTween-free).
/// Menggunakan EaseOutCubic + unscaledDeltaTime untuk transisi halus 150-260ms.
/// </summary>
public class CurugUIAnimator : MonoBehaviour
{
    private readonly Dictionary<CanvasGroup, Coroutine> activeFades = new Dictionary<CanvasGroup, Coroutine>();

    public static float EaseOutCubic(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        return 1f - inv * inv * inv;
    }

    public void TransitionScreen(CanvasGroup cg, bool visible, float duration = 0.18f, bool instant = false)
    {
        if (cg == null) return;

        if (activeFades.TryGetValue(cg, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
            activeFades.Remove(cg);
        }

        if (instant || duration <= 0.001f || !isActiveAndEnabled)
        {
            cg.alpha = visible ? 1f : 0f;
            cg.interactable = visible;
            cg.blocksRaycasts = visible;
            cg.gameObject.SetActive(visible);
            return;
        }

        if (visible)
        {
            if (!cg.gameObject.activeSelf)
            {
                cg.alpha = 0f;
                cg.gameObject.SetActive(true);
            }
            cg.interactable = true;
            cg.blocksRaycasts = true;
            activeFades[cg] = StartCoroutine(FadeRoutine(cg, 1f, duration, () => activeFades.Remove(cg)));
        }
        else
        {
            if (!cg.gameObject.activeSelf) return;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            activeFades[cg] = StartCoroutine(FadeRoutine(cg, 0f, duration * 0.75f, () =>
            {
                activeFades.Remove(cg);
                if (cg != null) cg.gameObject.SetActive(false);
            }));
        }
    }

    public Coroutine FadeCanvas(CanvasGroup cg, float targetAlpha, float duration = 0.22f, Action onComplete = null)
    {
        if (cg == null) return null;
        return StartCoroutine(FadeRoutine(cg, targetAlpha, duration, onComplete));
    }

    public Coroutine AnimatePreferredHeight(LayoutElement le, float targetHeight, float duration = 0.24f)
    {
        if (le == null) return null;
        return StartCoroutine(PreferredHeightRoutine(le, targetHeight, duration));
    }

    public Coroutine AnimateAnchoredY(RectTransform rt, float targetY, float duration = 0.22f)
    {
        if (rt == null) return null;
        return StartCoroutine(AnchoredYRoutine(rt, targetY, duration));
    }

    private static IEnumerator FadeRoutine(CanvasGroup cg, float targetAlpha, float duration, Action onComplete)
    {
        float start = cg.alpha;
        if (duration <= 0.001f)
        {
            cg.alpha = targetAlpha;
            onComplete?.Invoke();
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = EaseOutCubic(elapsed / duration);
            if (cg != null) cg.alpha = Mathf.Lerp(start, targetAlpha, k);
            yield return null;
        }

        if (cg != null) cg.alpha = targetAlpha;
        onComplete?.Invoke();
    }

    private static IEnumerator PreferredHeightRoutine(LayoutElement le, float targetHeight, float duration)
    {
        float start = le.preferredHeight;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = EaseOutCubic(elapsed / duration);
            if (le != null) le.preferredHeight = Mathf.Lerp(start, targetHeight, k);
            yield return null;
        }
        if (le != null) le.preferredHeight = targetHeight;
    }

    private static IEnumerator AnchoredYRoutine(RectTransform rt, float targetY, float duration)
    {
        float start = rt.anchoredPosition.y;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = EaseOutCubic(elapsed / duration);
            if (rt != null)
            {
                Vector2 p = rt.anchoredPosition;
                p.y = Mathf.Lerp(start, targetY, k);
                rt.anchoredPosition = p;
            }
            yield return null;
        }
        if (rt != null)
        {
            Vector2 p = rt.anchoredPosition;
            p.y = targetY;
            rt.anchoredPosition = p;
        }
    }
}
