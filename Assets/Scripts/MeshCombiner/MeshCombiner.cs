using UnityEngine;
using System.Collections.Generic;

public class MeshCombiner : MonoBehaviour
{
    void Start()
    {
        CombineGroundColliders();
    }

    public void CombineGroundColliders()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        List<CombineInstance> combineList = new List<CombineInstance>();

        foreach (MeshFilter filter in meshFilters)
        {
            // Skip the parent object itself and any objects missing a mesh
            if (filter.sharedMesh == null || filter.gameObject == gameObject)
                continue;

            CombineInstance ci = new CombineInstance();
            ci.mesh = filter.sharedMesh;
            ci.transform = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            combineList.Add(ci);

            // Destroy individual child colliders so the physics engine doesn't trip on seams
            Collider col = filter.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            // NOTICE: We are NO LONGER disabling the child MeshRenderers! 
            // They will stay visible.
        }

        // Create the unified physics mesh
        Mesh collisionMesh = new Mesh();
        collisionMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        collisionMesh.CombineMeshes(combineList.ToArray());

        // Add or get a MeshCollider on the parent and assign the unified mesh
        MeshCollider parentCollider = gameObject.GetComponent<MeshCollider>();
        if (parentCollider == null)
        {
            parentCollider = gameObject.AddComponent<MeshCollider>();
        }
        parentCollider.sharedMesh = collisionMesh;
    }
}