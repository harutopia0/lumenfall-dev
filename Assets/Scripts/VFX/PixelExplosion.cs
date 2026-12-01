using UnityEngine;
using UnityEngine.SceneManagement;
using Lumenfall.Core;

/// <summary>
/// Spawns a pooled Pixel_Explosion_VFX particle burst matching each opaque pixel of a sprite.
/// </summary>
public class PixelExplosion : MonoBehaviour
{
    [SerializeField] private ParticleSystem pixelParticlePrefab;
    [SerializeField] private float despawnDelay = 3.5f;

    /// <summary>
    /// Emits colored particles corresponding to <paramref name="sr"/> pixels and moves the particle object to the owning scene.
    /// </summary>
    /// <param name="sr">Source <see cref="SpriteRenderer"/> providing sprite texture pixels and transform.</param>
    /// <param name="extraVelocity">Legacy extra directional velocity parameter retained for caller signature compatibility.</param>
    public void Explode(SpriteRenderer sr, Vector2 extraVelocity)
    {
        if (sr == null || sr.sprite == null || pixelParticlePrefab == null) return;

        if (!TryBuildPixelParticles(sr, out ParticleSystem.Particle[] particles, out int validCount)) return;

        ParticleSystem ps = SpawnPooledParticleSystem();
        if (ps == null) return;

        if (gameObject.scene.isLoaded)
        {
            SceneManager.MoveGameObjectToScene(ps.gameObject, gameObject.scene);
        }

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.SetParticles(particles, validCount);
        ps.Play();
        DespawnPooledParticleSystem(ps.gameObject);
    }

    private static bool TryBuildPixelParticles(SpriteRenderer sr, out ParticleSystem.Particle[] particles, out int validCount)
    {
        Sprite sprite = sr.sprite;
        Rect rect = sprite.rect;
        Color[] pixels = sprite.texture.GetPixels((int)rect.x, (int)rect.y, (int)rect.width, (int)rect.height);

        validCount = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].a > 0.1f) validCount++;
        }

        if (validCount == 0)
        {
            particles = null;
            return false;
        }

        particles = new ParticleSystem.Particle[validCount];
        FillParticles(sr, sprite, pixels, particles);
        return true;
    }

    private static void FillParticles(SpriteRenderer sr, Sprite sprite, Color[] pixels, ParticleSystem.Particle[] particles)
    {
        Rect rect = sprite.rect;
        int width = (int)rect.width;
        int height = (int)rect.height;
        float ppu = sprite.pixelsPerUnit;
        Vector2 pivot = sprite.pivot;
        Vector3 worldPos = sr.transform.position;
        Vector3 lossyScale = sr.transform.lossyScale;

        int index = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color color = pixels[y * width + x];
                if (color.a <= 0.1f) continue;

                float localX = ((sr.flipX ? -(x - pivot.x) : (x - pivot.x)) / ppu) * lossyScale.x;
                float localY = ((sr.flipY ? -(y - pivot.y) : (y - pivot.y)) / ppu) * lossyScale.y;
                Vector3 particlePos = worldPos + new Vector3(localX, localY, 0f);

                Vector2 dirFromCenter = (particlePos - worldPos).normalized;
                if (dirFromCenter == Vector2.zero) dirFromCenter = Random.insideUnitCircle.normalized;

                particles[index].position = particlePos;
                particles[index].startColor = color;
                particles[index].startSize = 1.5f / ppu;
                particles[index].velocity = (dirFromCenter + new Vector2(0f, 0.35f)).normalized * Random.Range(4f, 7.5f);
                particles[index].startLifetime = Random.Range(2f, 3f);
                particles[index].remainingLifetime = particles[index].startLifetime;
                index++;
            }
        }
    }

    private ParticleSystem SpawnPooledParticleSystem()
    {
        if (PoolManager.HasInstance)
        {
            GameObject spawned = PoolManager.Instance.Spawn(pixelParticlePrefab.gameObject, Vector3.zero, Quaternion.identity);
            return spawned != null ? spawned.GetComponent<ParticleSystem>() : null;
        }
        return Instantiate(pixelParticlePrefab, Vector3.zero, Quaternion.identity);
    }

    private void DespawnPooledParticleSystem(GameObject psObj)
    {
        if (PoolManager.HasInstance) PoolManager.Instance.Despawn(psObj, despawnDelay);
        else Destroy(psObj, despawnDelay);
    }
}
