using System.Collections;
using UnityEngine;

// Все "сочные" эффекты в одном месте: частицы, тряска камеры, hit stop.
// Создаётся сам при старте игры (сцены трогать не нужно) и живёт между сценами.
public enum JuiceFx { PlayerHit, EnemyHit, Death, Dust, Heal, Win }

public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    // Читает CameraFollow: смещение камеры от тряски
    public Vector2 ShakeOffset { get; private set; }

    private const int PoolPerFx = 6;   // сколько ParticleSystem держим на каждый эффект
    private ParticleSystem[][] pools;
    private int[] nextIndex;
    private Material particleMaterial;

    private float shakeTimer, shakeDuration, shakeStrength;
    private Coroutine hitStopRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null) return;
        new GameObject("JuiceManager").AddComponent<JuiceManager>();
    }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        particleMaterial = Resources.Load<Material>("JuiceParticle");
        if (particleMaterial == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (s == null) s = Shader.Find("Sprites/Default");
            particleMaterial = new Material(s);
            Debug.LogWarning("JuiceParticle.mat не найден в Resources — использую запасной материал.");
        }

        int count = System.Enum.GetValues(typeof(JuiceFx)).Length;
        pools = new ParticleSystem[count][];
        nextIndex = new int[count];
        for (int i = 0; i < count; i++)
        {
            pools[i] = new ParticleSystem[PoolPerFx];
            for (int j = 0; j < PoolPerFx; j++)
                pools[i][j] = CreateSystem((JuiceFx)i);
        }
    }

    private void OnDisable() { RestoreTime(); }

    private void Update()
    {
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;   // работает и во время hit stop
            float k = Mathf.Clamp01(shakeTimer / shakeDuration);
            ShakeOffset = Random.insideUnitCircle * shakeStrength * k;
        }
        else ShakeOffset = Vector2.zero;
    }

    public void PlayerHurt(Vector3 pos) { Burst(JuiceFx.PlayerHit, pos); Shake(0.25f, 0.2f); HitStop(0.06f); }
    public void EnemyHurt(Vector3 pos)  { Burst(JuiceFx.EnemyHit, pos);  Shake(0.12f, 0.12f); HitStop(0.05f); }
    public void Died(Vector3 pos)       { Burst(JuiceFx.Death, pos);     Shake(0.4f, 0.35f); }
    public void EnemyDied(Vector3 pos)  { Burst(JuiceFx.Death, pos);     Shake(0.2f, 0.2f);  HitStop(0.05f); }
    public void Landed(Vector3 pos)     { Burst(JuiceFx.Dust, pos); }
    public void Healed(Vector3 pos)     { Burst(JuiceFx.Heal, pos); }
    public void Won(Vector3 pos)        { Burst(JuiceFx.Win, pos); }

    // ---------- Частицы ----------
    public void Burst(JuiceFx fx, Vector3 position)
    {
        int f = (int)fx;
        ParticleSystem ps = pools[f][nextIndex[f]];
        nextIndex[f] = (nextIndex[f] + 1) % PoolPerFx;   

        position.z = 0f;
        ps.transform.position = position;
        ps.Emit(Count(fx));
    }

    private static int Count(JuiceFx fx)
    {
        switch (fx)
        {
            case JuiceFx.PlayerHit: return 10;
            case JuiceFx.EnemyHit:  return 8;
            case JuiceFx.Death:     return 20;
            case JuiceFx.Dust:      return 6;
            case JuiceFx.Heal:      return 8;
            default:                return 30; // Win
        }
    }

    private ParticleSystem CreateSystem(JuiceFx fx)
    {
        var go = new GameObject("FX_" + fx);
        go.transform.SetParent(transform);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.useUnscaledTime = true;            
        main.maxParticles = 60;

        var emission = ps.emission; emission.enabled = false;   

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;

        Color a, b; float life, smin, smax, size, gravity;
        switch (fx)
        {
            case JuiceFx.PlayerHit: a = new Color(1f, 0.25f, 0.2f); b = new Color(1f, 0.7f, 0.2f); life = 0.4f; smin = 2f; smax = 5f; size = 0.12f; gravity = 1f; break;
            case JuiceFx.EnemyHit:  a = new Color(1f, 1f, 0.8f);    b = new Color(1f, 0.8f, 0.3f); life = 0.3f; smin = 2f; smax = 4f; size = 0.1f;  gravity = 0.5f; break;
            case JuiceFx.Death:     a = new Color(0.6f, 1f, 0.3f);  b = new Color(0.2f, 0.7f, 0.2f); life = 0.7f; smin = 2f; smax = 6f; size = 0.18f; gravity = 1.5f; break;
            case JuiceFx.Dust:      a = new Color(0.8f, 0.75f, 0.65f, 0.8f); b = new Color(0.6f, 0.55f, 0.5f, 0.8f); life = 0.35f; smin = 0.5f; smax = 1.5f; size = 0.15f; gravity = -0.1f; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(0.6f, 0.02f, 0.1f); break;
            case JuiceFx.Heal:      a = new Color(0.4f, 1f, 0.5f);  b = new Color(0.8f, 1f, 0.8f); life = 0.7f; smin = 0.5f; smax = 1.5f; size = 0.1f; gravity = -0.6f; break;
            default:                a = new Color(1f, 0.9f, 0.2f);  b = new Color(0.3f, 0.8f, 1f); life = 1.0f; smin = 3f; smax = 7f; size = 0.14f; gravity = 1f; break;
        }

        main.startLifetime = life;
        main.startSpeed = new ParticleSystem.MinMaxCurve(smin, smax);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;

        // уменьшаются и гаснут -> не закрывают врагов и кнопки
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.material = particleMaterial;
        r.sortingOrder = 20;   // выше фона, но частицы мелкие и короткие
        return ps;
    }

    // ---------- Тряска камеры ----------
    public void Shake(float strength, float duration)
    {
        // не перебиваем более сильную тряску слабой
        if (shakeTimer > 0f && strength < shakeStrength * (shakeTimer / shakeDuration)) return;
        shakeStrength = strength;
        shakeDuration = Mathf.Max(0.01f, duration);
        shakeTimer = shakeDuration;
    }
    public void HitStop(float duration)
    {
        if (PauseMenu.IsPaused) return;
        if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
        hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);   // не зависит от timeScale
        RestoreTime();
        hitStopRoutine = null;
    }

    // Время ВСЕГДА возвращается: в паузе остаётся 0, иначе 1
    private void RestoreTime()
    {
        Time.timeScale = PauseMenu.IsPaused ? 0f : 1f;
    }
}