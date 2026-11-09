using UnityEngine;
using TMPro;


public class UpgradeManager : MonoBehaviour
{
    
    public static UpgradeManager Instance;

    public UpgradeType[] currentChoices = new UpgradeType[3];

    [Header("Buttons")]
    public TextMeshProUGUI button1Text;
    public TextMeshProUGUI button2Text;
    public TextMeshProUGUI button3Text;

    private void Awake()
    {
        Instance  = this;
    }
    
    public void GenerateChoices()
    {
        currentChoices[0] = (UpgradeType)Random.Range(0, 12);
        currentChoices[1] = (UpgradeType)Random.Range(0, 12);
        currentChoices[2] = (UpgradeType)Random.Range(0, 12);

        button1Text.text = currentChoices[0].ToString();
        button2Text.text = currentChoices[1].ToString();
        button3Text.text = currentChoices[2].ToString();
    }

    public void PickUpgrade1()
    {
        ApplyUpgrade(currentChoices[0]);
    }

    
    public void PickUpgrade2()
    {
        ApplyUpgrade(currentChoices[1]);
    }

    
    public void PickUpgrade3()
    {
        ApplyUpgrade(currentChoices[2]);
    }

    private void ApplyUpgrade(UpgradeType upgrade)
    {
        switch (upgrade)
        {
        case UpgradeType.Damage:
            StatsManager.Instance.Damage += 5;
            StatsManager.Instance.EnemyHealth += 2;
            break;

        case UpgradeType.CriticalChance:
            StatsManager.Instance.CriticalChance += 5;
            break;

        case UpgradeType.CriticalDamageMultiplyer:
            StatsManager.Instance.CriticalDamageMultiplyer += 0.5f;
            break;

        case UpgradeType.FireRate:
            StatsManager.Instance.FireRate *= 0.9f;
            break;

        case UpgradeType.MagazineSize:
            StatsManager.Instance.MagazineSize += 2;
            break;

        case UpgradeType.ReloadTime:
            StatsManager.Instance.ReloadTime = Mathf.Max(0.2f, StatsManager.Instance.ReloadTime - 0.2f);
            break;

        case UpgradeType.MovementSpeed:
            StatsManager.Instance.MovementSpeed += 1f;
            break;

        case UpgradeType.DashSpeed:
            StatsManager.Instance.DashSpeed += 2f;
            break;

        case UpgradeType.DashCooldown:
            StatsManager.Instance.DashCooldown = Mathf.Max(0.1f, StatsManager.Instance.DashCooldown - 0.1f);
            break;

        case UpgradeType.CurrentHealth:
            StatsManager.Instance.CurrentHealth += 20;
            break; 
        }

        CloseUpgradeMenu();
    }


     private void CloseUpgradeMenu()
    {
        GameMaster.Instance.levelUpScreen.SetActive(false);

        Time.timeScale = 1f;
    }

}
