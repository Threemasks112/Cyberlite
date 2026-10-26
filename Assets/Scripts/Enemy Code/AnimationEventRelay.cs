using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    private EnemyAI mainEnemyScript;

    private void Awake()
    {
        // Finds EnemyAI on the parent GameObject
        mainEnemyScript = GetComponentInParent<EnemyAI>();
    }

    // Unity's Animation Event calls this function on the child model object
    public void ApplyDamage()
    {
        if (mainEnemyScript != null)
        {
            
            mainEnemyScript.ApplyDamage();
        }
    }
}