using System;
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    public event Action<int> OnCoinsChanged;

    [Header("Configuración de Recompensas")]
    [SerializeField] private int welcomeBonus = 15; // Monedas la primera vez que abre el juego
    [SerializeField] private int winReward = 5;     // Monedas por ganar
    [SerializeField] private int loseReward = 2;

    private const string COINS_KEY = "PlayerCoins";
    private const string FIRST_TIME_KEY = "HasReceivedWelcomeBonus";

    public int CurrentCoins { get; private set; }
    public int WinReward => winReward;
    public int LoseReward => loseReward;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCoins();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void LoadCoins()
    {
        // Si es la primera vez que juega, le damos el bono de bienvenida
        if (PlayerPrefs.GetInt(FIRST_TIME_KEY, 0) == 0)
        {
            CurrentCoins = welcomeBonus;
            PlayerPrefs.SetInt(COINS_KEY, CurrentCoins);
            PlayerPrefs.SetInt(FIRST_TIME_KEY, 1);
            PlayerPrefs.Save();
            Debug.Log($"[MONEDAS] Bono de bienvenida entregado: +{welcomeBonus} monedas.");
        }
        else
        {
            CurrentCoins = PlayerPrefs.GetInt(COINS_KEY, 0);
        }

        OnCoinsChanged?.Invoke(CurrentCoins);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;

        CurrentCoins += amount;
        SaveCoins();
        Debug.Log($"[MONEDAS] +{amount} monedas. Saldo actual: {CurrentCoins}");
    }
    public bool TrySpendCoins(int price)
    {
        if (price <= 0) return true;

        if (CurrentCoins >= price)
        {
            CurrentCoins -= price;
            SaveCoins();
            Debug.Log($"[MONEDAS] Compra exitosa (-{price}). Saldo restante: {CurrentCoins}");
            return true;
        }

        Debug.LogWarning($"[MONEDAS] Saldo insuficiente. Tenés {CurrentCoins} y sale {price}.");
        return false;
    }

    private void SaveCoins()
    {
        PlayerPrefs.SetInt(COINS_KEY, CurrentCoins);
        PlayerPrefs.Save();
        OnCoinsChanged?.Invoke(CurrentCoins);
    }

    [ContextMenu("Resetear Monedas (Test)")]
    public void ResetCoinsForTesting()
    {
        PlayerPrefs.DeleteKey(COINS_KEY);
        PlayerPrefs.DeleteKey(FIRST_TIME_KEY);
        LoadCoins();
    }

}
