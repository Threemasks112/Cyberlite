using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Fades any wall, pillar, or prop blocking the line of sight between the camera and the player
/// (Hades-style occlusion transparency) and restores its original URP opaque state afterward.
/// Attach this directly to your Main Camera.
/// </summary>
public class CameraOcclusionFader : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Leave empty to auto-find the Player transform at runtime.")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.1f, 0f);

    [Header("Detection")]
    [Tooltip("Layers that should fade when blocking the player (exclude Player, Enemy, UI, and Triggers).")]
    [SerializeField] private LayerMask occluderLayers = ~0;
    [SerializeField] private float castRadius = 0.45f;
    [SerializeField] private float cameraNearPadding = 0.3f;

    [Header("Fade Appearance")]
    [Range(0.05f, 0.9f)]
    [SerializeField] private float fadedAlpha = 0.25f;
    [SerializeField] private float fadeSpeed = 10f;

    private class FadedObjectState
    {
        public Renderer renderer;
        public Material[] originalMaterials;
        public Material[] instanceMaterials;
        public float currentAlpha = 1f;
        public bool isBlockingThisFrame;
    }

    private readonly Dictionary<Renderer, FadedObjectState> _trackedRenderers = new Dictionary<Renderer, FadedObjectState>();
    private readonly List<Renderer> _cleanupList = new List<Renderer>();
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[32];

    private void Start()
    {
        ResolveTarget();
    }

    private void ResolveTarget()
    {
        if (target != null) return;

        GameObject playerObj = GameObject.Find("Player");
        if (playerObj == null) playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) target = playerObj.transform;
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }

        // Reset blocking flags for this frame
        foreach (var pair in _trackedRenderers)
        {
            pair.Value.isBlockingThisFrame = false;
        }

        Vector3 aimPoint = target.position + targetOffset;
        Vector3 camPos = transform.position;
        Vector3 toTarget = aimPoint - camPos;
        float distance = toTarget.magnitude;

        if (distance > cameraNearPadding + 0.1f)
        {
            Vector3 dir = toTarget / distance;
            float castDistance = distance - cameraNearPadding;

            int hitCount = Physics.SphereCastNonAlloc(
                camPos,
                castRadius,
                dir,
                _hitBuffer,
                castDistance,
                occluderLayers,
                QueryTriggerInteraction.Ignore
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _hitBuffer[i].collider;
                if (col == null) continue;

                // Never fade the player, enemies, boss, or XP shards
                if (IsIgnoredEntity(col.transform)) continue;

                // Skip floor pieces directly beneath the player's feet
                if (_hitBuffer[i].point.y < target.position.y + 0.15f) continue;

                Renderer[] renderers = col.GetComponentsInChildren<Renderer>();
                for (int r = 0; r < renderers.Length; r++)
                {
                    Renderer rend = renderers[r];
                    if (rend == null || !rend.enabled) continue;
                    if (rend is ParticleSystemRenderer || rend is TrailRenderer || rend is LineRenderer) continue;

                    RegisterOrMarkBlocking(rend);
                }
            }
        }

        UpdateFadedRenderers();
    }

    private bool IsIgnoredEntity(Transform t)
    {
        if (t == target || t.IsChildOf(target)) return true;
        if (t.root.CompareTag("Player")) return true;
        if (t.GetComponentInParent<EnemyAI>() != null) return true;
        if (t.GetComponentInParent<BossAI>() != null) return true;
        if (t.GetComponentInParent<StatPickUp>() != null) return true;
        return false;
    }

    private void RegisterOrMarkBlocking(Renderer rend)
    {
        if (!_trackedRenderers.TryGetValue(rend, out FadedObjectState state))
        {
            Material[] shared = rend.sharedMaterials;
            Material[] instances = new Material[shared.Length];

            for (int i = 0; i < shared.Length; i++)
            {
                if (shared[i] == null) continue;
                instances[i] = new Material(shared[i]);
                SetMaterialTransparent(instances[i]);
            }

            rend.materials = instances;

            state = new FadedObjectState
            {
                renderer = rend,
                originalMaterials = shared,
                instanceMaterials = instances,
                currentAlpha = 1f,
                isBlockingThisFrame = true
            };

            _trackedRenderers.Add(rend, state);
        }
        else
        {
            state.isBlockingThisFrame = true;
        }
    }

    private void UpdateFadedRenderers()
    {
        _cleanupList.Clear();

        foreach (var pair in _trackedRenderers)
        {
            Renderer rend = pair.Key;
            FadedObjectState state = pair.Value;

            if (rend == null)
            {
                DestroyInstanceMaterials(state);
                _cleanupList.Add(rend);
                continue;
            }

            float targetAlpha = state.isBlockingThisFrame ? fadedAlpha : 1f;
            state.currentAlpha = Mathf.MoveTowards(state.currentAlpha, targetAlpha, fadeSpeed * Time.unscaledDeltaTime);

            for (int i = 0; i < state.instanceMaterials.Length; i++)
            {
                Material mat = state.instanceMaterials[i];
                if (mat == null) continue;

                if (mat.HasProperty("_BaseColor"))
                {
                    Color c = mat.GetColor("_BaseColor");
                    c.a = state.currentAlpha;
                    mat.SetColor("_BaseColor", c);
                }
                else if (mat.HasProperty("_Color"))
                {
                    Color c = mat.GetColor("_Color");
                    c.a = state.currentAlpha;
                    mat.SetColor("_Color", c);
                }
            }

            // Once fully restored to opaque, swap back to original shared materials and clean up
            if (!state.isBlockingThisFrame && state.currentAlpha >= 0.995f)
            {
                rend.sharedMaterials = state.originalMaterials;
                DestroyInstanceMaterials(state);
                _cleanupList.Add(rend);
            }
        }

        for (int i = 0; i < _cleanupList.Count; i++)
        {
            _trackedRenderers.Remove(_cleanupList[i]);
        }
    }

    private static void SetMaterialTransparent(Material mat)
    {
        // Configure Universal Render Pipeline (URP) Lit / Unlit shaders for alpha transparency
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f); // 0 = Opaque, 1 = Transparent
        }

        if (mat.HasProperty("_Blend"))
        {
            mat.SetFloat("_Blend", 0f); // Alpha blend
        }

        if (mat.HasProperty("_SrcBlend"))
        {
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        }

        if (mat.HasProperty("_DstBlend"))
        {
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        }

        if (mat.HasProperty("_ZWrite"))
        {
            mat.SetInt("_ZWrite", 0);
        }

        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
    }

    private static void DestroyInstanceMaterials(FadedObjectState state)
    {
        if (state.instanceMaterials == null) return;
        for (int i = 0; i < state.instanceMaterials.Length; i++)
        {
            if (state.instanceMaterials[i] != null)
            {
                Destroy(state.instanceMaterials[i]);
            }
        }
    }

    private void OnDestroy()
    {
        foreach (var pair in _trackedRenderers)
        {
            if (pair.Key != null && pair.Value.originalMaterials != null)
            {
                pair.Key.sharedMaterials = pair.Value.originalMaterials;
            }
            DestroyInstanceMaterials(pair.Value);
        }
        _trackedRenderers.Clear();
    }
}