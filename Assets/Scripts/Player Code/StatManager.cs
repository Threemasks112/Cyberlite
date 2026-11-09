using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Damage_Output")]
    public int Damage = 25;
    public int CriticalChance = 0;
    public float CriticalDamageMultiplyer = 1f;

    [Header ("Gun_Informastion")]
    public int MagazineSize = 5;
    public float FireRate = 1f;
    public float ReloadTime = 1.5f;
    public float BulletForce = 500f; 
    private float NextFireRound = 0f; //this is to make sure the reload works.. its weird like that so plz ignore for now


    [Header("Player_Stats")]
    public int CurrentHealth = 100;
    public float MovementSpeed = 5f;
    public float DashSpeed = 20f;
    public float DashDurastion = 0.2f;
    public float DashCooldown = 1f;
    public float Armor = 0; 

    [Header("Enemy Stats")]
    public int EnemyHealth = 100;
    public int EnemyDamage = 25; 
    public int EnemyArmor = 0;

    [Header("Enemy Stats")]
    public int BossHealth = 4000;
    public int BossDamage = 40; 
    public int BossArmor = 20; 


    private void Awake()
    {
        Instance = this;
    }



}
