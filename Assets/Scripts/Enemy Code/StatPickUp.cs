using UnityEngine;

public class StatPickUp : MonoBehaviour
{
    public int levelUpValue = 1;

    [Header("Ground Snap on Drop")]
    [SerializeField] private bool _snapToGroundOnStart = true;
    [SerializeField] private float _spawnHeightAboveFloor = 0.35f;
    [SerializeField] private float _raycastStartHeight = 5f;
    [SerializeField] private float _raycastMaxDistance = 30f;

    [Header("Pickup Motion (Retro Spin & Bob)")]
    [Tooltip("Drag your shard mesh child here. If left empty, uses this transform.")]
    [SerializeField] private Transform _visualTransform;
    [SerializeField] private float _spinSpeed = 95f;
    [SerializeField] private float _bobAmplitude = 0.16f;
    [SerializeField] private float _bobFrequency = 2.6f;

    [Header("Filled Ground Visibility Circle")]
    [SerializeField] private bool _showGroundCircle = true;
    [SerializeField] private float _circleRadius = 0.65f;
    [SerializeField] private float _groundOffset = 0.04f;
    [SerializeField] private LayerMask _groundLayer = ~0;
    [SerializeField] private Material _circleMaterial;
    [ColorUsage(true, true)]
    [SerializeField] private Color _circleColor = new Color(0.15f, 1f, 0.85f, 0.35f);

    private Vector3 _baseVisualLocalPos;
    private float _bobPhase;
    private GameObject _circleObj;
    private Mesh _circleMesh;
    private Material _instanceMaterial;
    private Vector3 _lastCircleCenter;
    private bool _hasCircleCenter;

    public static void ClearAllPickups()
    {
        StatPickUp[] pickups = FindObjectsByType<StatPickUp>(FindObjectsSortMode.None);
        for (int i = 0; i < pickups.Length; i++)
        {
            if (pickups[i] != null)
            {
                Destroy(pickups[i].gameObject);
            }
        }
    }

    private void Awake()
    {
        if (_visualTransform == null)
        {
            _visualTransform = transform;
        }

        _baseVisualLocalPos = _visualTransform.localPosition;
        _bobPhase = Random.Range(0f, Mathf.PI * 2f);

        if (_snapToGroundOnStart)
        {
            SnapToGround();
        }

        if (_showGroundCircle)
        {
            CreateFilledGroundCircle();
        }
    }

    private void Start()
    {
        if (_snapToGroundOnStart)
        {
            SnapToGround();
        }

        if (_showGroundCircle)
        {
            UpdateGroundCircle(force: true);
        }
    }

    private void Update()
    {
        float t = Time.time * _bobFrequency + _bobPhase;
        float bobY = Mathf.Sin(t) * _bobAmplitude;

        _visualTransform.Rotate(Vector3.up, _spinSpeed * Time.deltaTime, Space.World);
        Vector3 localPos = _baseVisualLocalPos;
        localPos.y += bobY;
        _visualTransform.localPosition = localPos;

        if (_showGroundCircle)
        {
            UpdateGroundCircle(force: false);
        }
    }

    private bool TryRaycastFloor(Vector3 start, float maxDistance, LayerMask mask, out float floorY)
    {
        RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, maxDistance, mask, QueryTriggerInteraction.Ignore);

        bool found = false;
        float bestY = float.NegativeInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;

            if (col.GetComponentInParent<EnemyAI>() != null ||
                col.GetComponentInParent<BossAI>() != null ||
                col.GetComponentInParent<PlayerHealth>() != null ||
                col.GetComponentInParent<StatPickUp>() != null)
            {
                continue;
            }

            if (hits[i].point.y > bestY)
            {
                bestY = hits[i].point.y;
                found = true;
            }
        }

        floorY = bestY;
        return found;
    }

    private bool TryGetFloorHeight(Vector3 origin, float rayHeight, float maxDistance, out float floorY)
    {
        Vector3 start = origin + Vector3.up * rayHeight;

        if (TryRaycastFloor(start, maxDistance, _groundLayer, out floorY))
        {
            return true;
        }

        // Fallback if the floor mesh uses a different layer than _groundLayer
        return TryRaycastFloor(start, maxDistance, ~0, out floorY);
    }

    private void SnapToGround()
    {
        if (TryGetFloorHeight(transform.position, _raycastStartHeight, _raycastMaxDistance, out float floorY))
        {
            Vector3 groundedPos = transform.position;
            groundedPos.y = floorY + _spawnHeightAboveFloor;
            transform.position = groundedPos;

            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.isKinematic = true;
            }
        }
    }

    private void CreateFilledGroundCircle()
    {
        _circleObj = new GameObject("ShardGroundDisc");

        MeshFilter mf = _circleObj.AddComponent<MeshFilter>();
        MeshRenderer mr = _circleObj.AddComponent<MeshRenderer>();

        _circleMesh = BuildDiscMesh(_circleRadius, 32);
        mf.sharedMesh = _circleMesh;

        if (_circleMaterial != null)
        {
            _instanceMaterial = new Material(_circleMaterial);
        }
        else
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
            if (unlitShader == null) unlitShader = Shader.Find("Sprites/Default");
            _instanceMaterial = new Material(unlitShader);
        }

        if (_instanceMaterial.HasProperty("_BaseColor"))
            _instanceMaterial.SetColor("_BaseColor", _circleColor);
        if (_instanceMaterial.HasProperty("_Color"))
            _instanceMaterial.SetColor("_Color", _circleColor);

        mr.sharedMaterial = _instanceMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private Mesh BuildDiscMesh(float radius, int segments)
    {
        Mesh mesh = new Mesh();
        mesh.name = "ShardDiscMesh";

        Vector3[] vertices = new Vector3[segments + 1];
        int[] triangles = new int[segments * 3];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

            int triIndex = i * 3;
            triangles[triIndex] = 0;
            triangles[triIndex + 1] = i + 1;
            triangles[triIndex + 2] = i + 2 <= segments ? i + 2 : 1;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void UpdateGroundCircle(bool force)
    {
        if (_circleObj == null) return;

        float floorY = transform.position.y - _groundOffset;
        if (TryGetFloorHeight(transform.position, 5f, 30f, out float hitFloorY))
        {
            floorY = hitFloorY + _groundOffset;
        }

        Vector3 center = new Vector3(transform.position.x, floorY, transform.position.z);
        if (!force && _hasCircleCenter && (center - _lastCircleCenter).sqrMagnitude < 0.0001f)
        {
            return;
        }

        _lastCircleCenter = center;
        _hasCircleCenter = true;
        _circleObj.transform.position = center;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !PlayerHealth.PlayerIsDead)
        {
            if (GameMaster.Instance != null)
            {
                int bonusXp = (GameModeState.IsEndlessMode && GameModeState.ActiveModifier == LoopModifierType.OverclockedEnemies) ? 1 : 0;
                GameMaster.Instance.AddXP(levelUpValue + bonusXp);
            }

            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (_circleObj != null)
        {
            Destroy(_circleObj);
        }
        if (_circleMesh != null)
        {
            Destroy(_circleMesh);
        }
        if (_instanceMaterial != null)
        {
            Destroy(_instanceMaterial);
        }
    }
}