using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DashGhost : MonoBehaviour
{
    [Header("Ghost Settings")]
    [SerializeField] private int _ghostCount = 5; // <--- Adjust total ghosts spawned here!
    [SerializeField] private float _ghostLifetime = 0.35f; // How long each ghost stays visible
    [SerializeField] private Material _ghostMaterial; // Transparent / glowing neon material

    private SkinnedMeshRenderer[] _skinnedRenderers;
    private readonly List<GameObject> _liveGhosts = new List<GameObject>();

    public void SpawnGhosts(GameObject characterModel, float dashDuration)
    {
        StartCoroutine(GhostRoutine(characterModel, dashDuration));
    }

    // Removes every ghost straight away and stops any still waiting to spawn (used when changing rooms)
    public void ClearGhosts()
    {
        StopAllCoroutines();

        foreach (GameObject ghost in _liveGhosts)
        {
            if (ghost != null) Destroy(ghost);
        }
        _liveGhosts.Clear();
    }

    private IEnumerator GhostRoutine(GameObject characterModel, float dashDuration)
    {
        _skinnedRenderers = characterModel.GetComponentsInChildren<SkinnedMeshRenderer>();

        // Calculate time gap between each ghost based on desired count
        float spawnInterval = dashDuration / Mathf.Max(1, _ghostCount);

        for (int i = 0; i < _ghostCount; i++)
        {
            GameObject ghostObj = new GameObject("DashGhostSnapshot");
            ghostObj.transform.position = characterModel.transform.position;
            ghostObj.transform.rotation = characterModel.transform.rotation;
            ghostObj.transform.localScale = characterModel.transform.lossyScale;

            foreach (var smr in _skinnedRenderers)
            {
                if (!smr.enabled) continue;

                Mesh mesh = new Mesh();
                smr.BakeMesh(mesh);

                GameObject subGhost = new GameObject("SubGhost");
                subGhost.transform.SetParent(ghostObj.transform, false);
                subGhost.transform.position = smr.transform.position;
                subGhost.transform.rotation = smr.transform.rotation;

                MeshFilter filter = subGhost.AddComponent<MeshFilter>();
                filter.mesh = mesh;

                MeshRenderer mr = subGhost.AddComponent<MeshRenderer>();
                mr.material = _ghostMaterial != null ? _ghostMaterial : smr.sharedMaterial;
            }

            // Destroy snapshot after its lifetime ends
            _liveGhosts.RemoveAll(g => g == null);
            _liveGhosts.Add(ghostObj);
            Destroy(ghostObj, _ghostLifetime);

            // Wait in unscaled real-time so it works smoothly during Sandevistan slow motion
            yield return new WaitForSecondsRealtime(spawnInterval);
        }
    }
}