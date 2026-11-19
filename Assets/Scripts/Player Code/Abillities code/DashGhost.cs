using System.Collections;
using UnityEngine;

public class DashGhost : MonoBehaviour
{
    [Header("Ghost Settings")]
    [SerializeField] private int _ghostCount = 5;
    [SerializeField] private float _ghostLifetime = 0.35f;
    [SerializeField] private Material _ghostMaterial;

    private SkinnedMeshRenderer[] _skinnedRenderers;

    public void SpawnGhosts(GameObject characterModel, float dashDuration)
    {
        StartCoroutine(GhostRoutine(characterModel, dashDuration));
    }

    private IEnumerator GhostRoutine(GameObject characterModel, float dashDuration)
    {
        _skinnedRenderers = characterModel.GetComponentsInChildren<SkinnedMeshRenderer>();
        float spawnInterval = dashDuration / Mathf.Max(1, _ghostCount);

        for (int i = 0; i < _ghostCount; i++)
        {
            if (characterModel == null) yield break;

            GameObject ghostObj = new GameObject("DashGhostSnapshot");
            ghostObj.transform.position = Vector3.zero;
            ghostObj.transform.rotation = Quaternion.identity;
            ghostObj.transform.localScale = Vector3.one; // Prevent double-scaling!

            foreach (var smr in _skinnedRenderers)
            {
                if (smr == null || !smr.enabled) continue;

                Mesh mesh = new Mesh();
                // BakeMesh(mesh, true) bakes the exact current world scale of the SkinnedMeshRenderer
                smr.BakeMesh(mesh, true);

                GameObject subGhost = new GameObject("SubGhost");
                subGhost.transform.SetParent(ghostObj.transform, false);
                subGhost.transform.position = smr.transform.position;
                subGhost.transform.rotation = smr.transform.rotation;
                subGhost.transform.localScale = Vector3.one;

                MeshFilter filter = subGhost.AddComponent<MeshFilter>();
                filter.mesh = mesh;

                MeshRenderer mr = subGhost.AddComponent<MeshRenderer>();
                mr.material = _ghostMaterial != null ? _ghostMaterial : smr.sharedMaterial;
            }

            Destroy(ghostObj, _ghostLifetime);
            yield return new WaitForSecondsRealtime(spawnInterval);
        }
    }
}