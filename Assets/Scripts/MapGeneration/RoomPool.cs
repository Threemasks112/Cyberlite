using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A pool of room prefabs the MapGenerator can draw from.
/// Create one via: Assets > Create > Cyberlite > Room Pool
/// </summary>
[CreateAssetMenu(menuName = "Cyberlite/Room Pool", fileName = "RoomPool")]
public class RoomPool : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public Room prefab;

        [Tooltip("Higher = more likely to be picked.")]
        [Min(0f)] public float weight = 1f;

        [Tooltip("Earliest room number this can appear at (1 = first room after the start area).")]
        [Min(1)] public int minDepth = 1;

        [Tooltip("Latest room number this can appear at.")]
        [Min(1)] public int maxDepth = 99;
    }

    public List<Entry> rooms = new List<Entry>();

    /// <summary>
    /// Picks up to 'count' different rooms valid for 'depth', weighted by Entry.weight.
    /// Rooms in 'avoid' (e.g. recently played) are skipped unless there aren't enough others.
    /// </summary>
    public List<Room> PickDistinct(System.Random rng, int count, int depth, ICollection<Room> avoid)
    {
        var candidates = new List<Entry>();
        foreach (var e in rooms)
            if (e.prefab != null && e.weight > 0f && depth >= e.minDepth && depth <= e.maxDepth
                && (avoid == null || !avoid.Contains(e.prefab)))
                candidates.Add(e);

        // Not enough fresh rooms: allow repeats of recently played ones.
        if (candidates.Count < count && avoid != null && avoid.Count > 0)
            return PickDistinct(rng, count, depth, null);

        var result = new List<Room>();
        while (result.Count < count && candidates.Count > 0)
        {
            float total = 0f;
            foreach (var c in candidates) total += c.weight;

            float roll = (float)rng.NextDouble() * total;
            int index = candidates.Count - 1;
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= candidates[i].weight;
                if (roll <= 0f) { index = i; break; }
            }

            result.Add(candidates[index].prefab);
            candidates.RemoveAt(index); // no duplicates behind two doors
        }

        if (result.Count < count)
            Debug.LogWarning($"RoomPool '{name}': only {result.Count} room(s) valid for depth {depth}, wanted {count}.");

        return result;
    }
}
