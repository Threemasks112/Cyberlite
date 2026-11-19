using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DashGhost : MonoBehaviour
{
    [Header("Ghost Settings")]
    [SerializeField] private int _ghostCount = 5;
    [SerializeField] private float _ghostLifetime = 0.35f;
    [SerializeField] private Material _ghostMaterial;

    private SkinnedMeshRenderer[] _skinnedRenderers;
    private readonly List<GameObject> _activeGhosts = new List<GameObject>();

    public void SpawnGhosts(GameObject characterModel, float dashDuration)
    {
        StartCoroutine(GhostRoutine(characterModel, dashDuration));
    }

    // Stops ghost spawning and destroys any active afterimages during room transitions
    public void ClearGhosts()
    {
        StopAllCoroutines();

        for (int i = _activeGhosts.Count - 1; i >= 0; i--)
        {
            if (_activeGhosts[i] != null)
            {
                Destroy(_activeGhosts[i]);
            }
        }
        _activeGhosts.Clear();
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
            ghostObj.transform.localScale = Vector3.one;

            foreach (var smr in _skinnedRenderers)
            {
                if (smr == null || !smr.enabled) continue;

                Mesh mesh = new Mesh();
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

            _activeGhosts.Add(ghostObj);
            StartCoroutine(DestroyGhostAfterDelay(ghostObj, _ghostLifetime));
            yield return new WaitForSecondsRealtime(spawnInterval);
        }
    }

    private IEnumerator DestroyGhostAfterDelay(GameObject ghostObj, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        _activeGhosts.Remove(ghostObj);
        if (ghostObj != null)
        {
            Destroy(ghostObj);
        }
    }
}