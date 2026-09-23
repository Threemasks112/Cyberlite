using UnityEngine;
using UnityEngine.SceneManagement; // Required to manage and load scenes

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        Debug.Log("Player took " + damage + " damage! HP left: " + currentHealth);

        if (currentHealth <= 0)
        {
            Debug.Log("Game Over - Player died!");
            RestartGame();
        }
    }

    private void RestartGame()
    {
        // Reloads the currently active scene to restart the level
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}