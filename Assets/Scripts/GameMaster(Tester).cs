using UnityEngine;

public class GameMaster : MonoBehaviour
{
    public GameObject enemySpawner1;
    public GameObject enemySpawner2;
    public GameObject enemySpawner3;
    public GameObject enemySpawner4;
    


    public int enemyAlive = 0;

    public void RegisterEnemy()
    {
        enemyAlive++;
    }

}
