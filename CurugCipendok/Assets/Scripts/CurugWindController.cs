using UnityEngine;

/// <summary>
/// Mengendalikan kekuatan angin global shader (_CurugWindStrength) untuk shader Curug/VegetationSway:
///   Cerah   = 0.25 (goyang pelan)
///   Gerimis = 0.60 (goyang sedang)
///   Badai   = 1.50 (goyang kencang)
/// Tanpa alokasi memori per frame; ID shader di-cache dengan Shader.PropertyToID.
/// </summary>
public class CurugWindController : MonoBehaviour
{
    [Header("Kekuatan Angin per Cuaca")]
    public float windCerah = 0.25f;
    public float windGerimis = 0.60f;
    public float windBadai = 1.50f;

    [Header("Transisi")]
    [Tooltip("Semakin besar, perubahan kekuatan angin semakin cepat")]
    public float blendSpeed = 1.2f;

    private static readonly int WindStrengthId = Shader.PropertyToID("_CurugWindStrength");

    private float currentWind = 0.25f;
    private float targetWind = 0.25f;
    private bool isDirty;

    public float CurrentWind => currentWind;

    void Awake()
    {
        currentWind = windCerah;
        targetWind = windCerah;
        Shader.SetGlobalFloat(WindStrengthId, currentWind);
    }

    /// <summary>
    /// Dipanggil CurugWeatherVisuals saat cuaca berubah.
    /// </summary>
    public void SetWeather(WeatherState state, bool instant = false)
    {
        switch (state)
        {
            case WeatherState.Gerimis: targetWind = windGerimis; break;
            case WeatherState.Badai:   targetWind = windBadai;   break;
            default:                   targetWind = windCerah;   break;
        }

        if (instant)
        {
            currentWind = targetWind;
            Shader.SetGlobalFloat(WindStrengthId, currentWind);
            isDirty = false;
        }
        else
        {
            isDirty = true;
        }
    }

    void Update()
    {
        if (!isDirty) return;

        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
        currentWind = Mathf.Lerp(currentWind, targetWind, k);

        if (Mathf.Abs(currentWind - targetWind) < 0.002f)
        {
            currentWind = targetWind;
            isDirty = false;
        }

        Shader.SetGlobalFloat(WindStrengthId, currentWind);
    }
}
