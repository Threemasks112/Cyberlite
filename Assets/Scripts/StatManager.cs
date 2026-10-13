using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Combat_Stats")]
    public int damage = 25;
    public int criticalChance = 0;
    public float criticalDamageMultiplyer = 1f;

    [Header ("Gun_Stats")]
    public int magazineSize = 5;
    public float fireRate = 1f;
    public float reloadTime = 2f;
    public float bulletForce = 500f; 
    private float nextFireRound = 0f; //this is to make sure the reload works.. its weird like that so plz ignore for now


    [Header("Player_Stats")]
    public int currentHealth = 100;
    public int movementSpeed;
    public float dashSpeed;
    public float dashrange;
    public float dashCooldown;
    public float armor; 

    [Header("Level_one_enemy_Stats")]
    public int enemyHealth = 100;
    

    private void Awake()
    {
        Instance = this;
    }



}
