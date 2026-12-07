using UnityEngine;

/// <summary>
/// Menghasilkan partikel cipratan air (Splash) dan kabut uap air (Mist)
/// di dasar air terjun Curug Cipendok agar tampak hidup dan realistis.
/// </summary>
public class CurugSplashMistSystem : MonoBehaviour
{
    private ParticleSystem splashPS;
    private ParticleSystem mistPS;

    void Awake()
    {
        CreateSplashAndMist();
    }

    void CreateSplashAndMist()
    {
        // Posisi dasar jatuhnya air terjun ke kolam/sungai
        Vector3 basePosition = new Vector3(-3.1f, 12.0f, -25.0f);

        // 1. SPLASH PARTICLES (Percikan buih air)
        GameObject splashObj = new GameObject("Waterfall_Splash");
        splashObj.transform.SetParent(transform);
        splashObj.transform.localPosition = basePosition;
        splashObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Ke atas

        splashPS = splashObj.AddComponent<ParticleSystem>();
        var splashMain = splashPS.main;
        splashMain.duration = 1f;
        splashMain.loop = true;
        splashMain.startLifetime = 0.6f;
        splashMain.startSpeed = 8f;
        splashMain.startSize = 0.4f;
        splashMain.startColor = new Color(0.9f, 0.95f, 1f, 0.75f);
        splashMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        splashMain.scalingMode = ParticleSystemScalingMode.Hierarchy;
        splashMain.gravityModifier = 1.5f; // Partikel memercik lalu jatuh lagi

        var splashShape = splashPS.shape;
        splashShape.shapeType = ParticleSystemShapeType.Cone;
        splashShape.angle = 25f;
        splashShape.radius = 2.5f;

        var splashEmission = splashPS.emission;
        splashEmission.rateOverTime = 150f;

        // 2. MIST PARTICLES (Uap kabut air terjun)
        GameObject mistObj = new GameObject("Waterfall_Mist");
        mistObj.transform.SetParent(transform);
        mistObj.transform.localPosition = basePosition + new Vector3(0, 1.5f, 0);
        mistObj.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        mistPS = mistObj.AddComponent<ParticleSystem>();
        var mistMain = mistPS.main;
        mistMain.duration = 1f;
        mistMain.loop = true;
        mistMain.startLifetime = 1.8f;
        mistMain.startSpeed = 2.5f;
        mistMain.startSize = 3.5f;
        mistMain.startColor = new Color(0.9f, 0.95f, 1f, 0.18f); // Kabut sangat transparan lembut
        mistMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        mistMain.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var mistShape = mistPS.shape;
        mistShape.shapeType = ParticleSystemShapeType.Sphere;
        mistShape.radius = 3.0f;

        var mistEmission = mistPS.emission;
        mistEmission.rateOverTime = 25f;
    }

    /// <summary>
    /// Intensitas percikan membesar saat debit hujan bertambah
    /// </summary>
    public void SetIntensity(WeatherState state)
    {
        if (splashPS == null || mistPS == null) return;

        var splashEmission = splashPS.emission;
        var mistEmission = mistPS.emission;

        switch (state)
        {
            case WeatherState.Cerah:
                splashEmission.rateOverTime = 120f;
                mistEmission.rateOverTime = 20f;
                break;
            case WeatherState.Gerimis:
                splashEmission.rateOverTime = 250f;
                mistEmission.rateOverTime = 45f;
                break;
            case WeatherState.Badai:
                splashEmission.rateOverTime = 600f; // Percikan air bergolak dahsyat
                mistEmission.rateOverTime = 90f;
                break;
        }
    }
}
