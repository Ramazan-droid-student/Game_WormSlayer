using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Пул пуль: вместо Instantiate/Destroy пуля выключается и используется снова.
// Создаётся сам при первом выстреле и живёт только в текущей сцене.
public class ProjectilePool : MonoBehaviour
{
    private static ProjectilePool instance;

    // На каждый префаб пули свой пул
    private readonly Dictionary<Projectile, ObjectPool<Projectile>> pools =
        new Dictionary<Projectile, ObjectPool<Projectile>>();

    public static Projectile Spawn(Projectile prefab, Vector3 position)
    {
        if (instance == null)
            instance = new GameObject("ProjectilePool").AddComponent<ProjectilePool>();

        Projectile p = instance.GetPool(prefab).Get();
        p.Place(position);
        return p;
    }

    private ObjectPool<Projectile> GetPool(Projectile prefab)
    {
        if (pools.TryGetValue(prefab, out ObjectPool<Projectile> existing))
            return existing;

        ObjectPool<Projectile> pool = null;
        pool = new ObjectPool<Projectile>(
            createFunc: () =>
            {
                Projectile p = Instantiate(prefab, transform);
                p.SetPool(pool);                       // пуля сама вернётся в этот пул
                return p;
            },
            actionOnGet: p => p.gameObject.SetActive(true),
            actionOnRelease: p => p.gameObject.SetActive(false),
            actionOnDestroy: p => { if (p != null) Destroy(p.gameObject); },
            collectionCheck: false,
            defaultCapacity: 8,
            maxSize: 32);

        pools.Add(prefab, pool);
        return pool;
    }
}