using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Combat_Stats")]
    public int damage = 25;
    public int critChance = 0;
    public float critDamageMultiplyer = 1f;

    [Header ("Gun Stats")]
    public int MagazineSize = 5;
    public float fireRate = 1f;
    public float reloadTime = 2f;
    public float bulletForce = 500f; 
    private float nextFireRound = 0f;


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
