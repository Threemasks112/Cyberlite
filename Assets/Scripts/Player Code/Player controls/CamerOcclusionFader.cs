using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

/// <summary>
/// Fades ONLY foreground walls, pillars, and props strictly between the camera and
/// the player (or FOV-visible enemies/bosses). Upper/back walls behind the player
/// never fade. Supports both Perspective and Orthographic cameras.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraOcclusionFader : MonoBehaviour
{
    [Header("Player Target")]
    [Tooltip("Leave empty to auto-find the Player transform at runtime.")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.1f, 0f);
    [Tooltip("Small horizontal clearance around the player for foreground walls right next to the player.")]
    [SerializeField] private float playerWallClearance = 0.45f;

    [Header("Depth Filtering (Prevents Fading Upper/Back Walls)")]
    [Tooltip("How far in front of the player/enemy a wall must be (along the camera sightline) to count as blocking.")]
    [SerializeField] private float subjectDepthMargin = 0.45f;

    [Header("Enemy & Boss Visibility (Camera FOV)")]
    [SerializeField] private bool fadeForEnemiesInView = true;
    [Tooltip("Small padding outside screen edges so enemies entering the frame fade walls smoothly.")]
    [SerializeField] private float viewportPadding = 0.05f;
    [SerializeField] private float enemyCastRadius = 0.35f;
    [SerializeField] private float enemyScanInterval = 0.15f;

    [Header("Detection")]
    [Tooltip("Layers that should fade when blocking vision (exclude Player, Enemy, UI, and Triggers).")]
    [SerializeField] private LayerMask occluderLayers = ~0;
    [SerializeField] private float castRadius = 0.35f;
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

    private Camera _cam;
    private readonly Dictionary<Renderer, FadedObjectState> _trackedRenderers = new Dictionary<Renderer, FadedObjectState>();
    private readonly List<Renderer> _cleanupList = new List<Renderer>();
    private readonly RaycastHit[] _hitBuffer = new RaycastHit[48];
    private readonly List<Transform> _cachedEnemies = new List<Transform>();
    private readonly HashSet<Transform> _enemySet = new HashSet<Transform>();
    private float _nextEnemyScanTime;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
    }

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
        if (_cam == null) _cam = GetComponent<Camera>();

        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }

        foreach (var pair in _trackedRenderers)
        {
            pair.Value.isBlockingThisFrame = false;
        }

        Vector3 playerAim = target.position + targetOffset;

        // 1. Cast directly to the player + tight foreground clearance points
        CastSightlineToPoint(playerAim, castRadius, target.position.y + 0.35f);

        if (playerWallClearance > 0.05f)
        {
            Vector3 forwardFlat = transform.forward;
            forwardFlat.y = 0f;
            if (forwardFlat.sqrMagnitude > 0.001f)
            {
                Vector3 towardCam = -forwardFlat.normalized;
                Vector3 side = Vector3.Cross(Vector3.up, towardCam);

                // Bias clearance toward the camera side so back/upper walls never get grazed
                Vector3 camBias = towardCam * (playerWallClearance * 0.5f);
                CastSightlineToPoint(playerAim + camBias + side * playerWallClearance, castRadius * 0.7f, target.position.y + 0.35f);
                CastSightlineToPoint(playerAim + camBias - side * playerWallClearance, castRadius * 0.7f, target.position.y + 0.35f);
            }
        }

        // 2. Reveal active enemies or bosses inside the camera's FOV
        if (fadeForEnemiesInView && _cam != null)
        {
            RefreshEnemyCacheIfNeeded();

            float minBounds = -viewportPadding;
            float maxBounds = 1f + viewportPadding;

            for (int i = 0; i < _cachedEnemies.Count; i++)
            {
                Transform enemy = _cachedEnemies[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                Vector3 enemyAim = enemy.position + targetOffset;
                Vector3 vp = _cam.WorldToViewportPoint(enemyAim);

                if (vp.z <= 0f || vp.x < minBounds || vp.x > maxBounds || vp.y < minBounds || vp.y > maxBounds)
                    continue;

                CastSightlineToPoint(enemyAim, enemyCastRadius, enemy.position.y + 0.2f);
            }
        }

        UpdateFadedRenderers();
    }

    private void RefreshEnemyCacheIfNeeded()
    {
        if (Time.unscaledTime < _nextEnemyScanTime) return;
        _nextEnemyScanTime = Time.unscaledTime + enemyScanInterval;

        _cachedEnemies.Clear();
        _enemySet.Clear();

        NavMeshAgent[] agents = FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < agents.Length; i++)
        {
            if (agents[i] == null) continue;
            Transform root = agents[i].transform;
            if (IsPlayerTransform(root)) continue;

            if (_enemySet.Add(root))
                _cachedEnemies.Add(root);
        }

        GameObject[] taggedEnemies = GameObject.FindGameObjectsWithTag("Enemy");
        for (int i = 0; i < taggedEnemies.Length; i++)
        {
            if (taggedEnemies[i] == null) continue;
            Transform root = taggedEnemies[i].transform;
            if (IsPlayerTransform(root)) continue;

            if (_enemySet.Add(root))
                _cachedEnemies.Add(root);
        }
    }

    private void CastSightlineToPoint(Vector3 aimPoint, float radius, float minHitY)
    {
        Vector3 rayOrigin;
        Vector3 rayDir;
        float fullSubjectDistance;

        if (_cam != null && _cam.orthographic)
        {
            Vector3 vp = _cam.WorldToViewportPoint(aimPoint);
            Ray orthoRay = _cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));
            rayOrigin = orthoRay.origin;
            rayDir = orthoRay.direction;
            fullSubjectDistance = Vector3.Dot(aimPoint - rayOrigin, rayDir);
        }
        else
        {
            rayOrigin = transform.position;
            Vector3 toTarget = aimPoint - rayOrigin;
            fullSubjectDistance = toTarget.magnitude;
            if (fullSubjectDistance <= cameraNearPadding + subjectDepthMargin + 0.1f) return;
            rayDir = toTarget / fullSubjectDistance;
        }

        // Stop the cast BEFORE reaching the subject's depth so back/upper walls behind them never hit
        float maxCastDistance = fullSubjectDistance - subjectDepthMargin;
        if (maxCastDistance <= cameraNearPadding + 0.05f) return;

        int hitCount = Physics.SphereCastNonAlloc(
            rayOrigin,
            radius,
            rayDir,
            _hitBuffer,
            maxCastDistance,
            occluderLayers,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hitBuffer[i];
            Collider col = hit.collider;
            if (col == null) continue;

            if (IsIgnoredEntity(col.transform)) continue;

            // Ignore floors and flat horizontal surfaces
            if (hit.normal.y > 0.65f) continue;

            // Ignore floor trims below cutoff height
            if (hit.point.y < minHitY) continue;

            // Double-check actual 3D contact point depth so wide sphere edges behind the subject are ignored
            float contactDepth = Vector3.Dot(hit.point - rayOrigin, rayDir);
            if (contactDepth >= fullSubjectDistance - subjectDepthMargin) continue;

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

    private bool IsPlayerTransform(Transform t)
    {
        if (target != null && (t == target || t.IsChildOf(target))) return true;
        return t.root.CompareTag("Player");
    }

    private bool IsIgnoredEntity(Transform t)
    {
        if (IsPlayerTransform(t)) return true;
        if (t.root.CompareTag("Enemy")) return true;
        if (t.GetComponentInParent<NavMeshAgent>() != null) return true;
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
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f);
        }

        if (mat.HasProperty("_Blend"))
        {
            mat.SetFloat("_Blend", 0f);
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