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
}
