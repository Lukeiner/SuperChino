using System.Collections;
using TMPro;
using UnityEngine;
public class CoinDisplayUI : MonoBehaviour
{
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private Transform iconTransform;
    [SerializeField] private string prefix = "Monedas: ";

    private Coroutine bounceCoroutine;

    private void OnEnable()
    {
        if (CurrencyManager.Instance != null)
        {
            CurrencyManager.Instance.OnCoinsChanged += OnCoinsUpdated;
            coinsText.text = $"{prefix}{CurrencyManager.Instance.CurrentCoins}";
        }
    }
    private void OnDisable()
    {
        if (CurrencyManager.Instance != null)
            CurrencyManager.Instance.OnCoinsChanged -= OnCoinsUpdated;
    }
    private void OnCoinsUpdated(int currentCoins)
    {
        if (coinsText != null)
            coinsText.text = $"{prefix}{currentCoins}";

        // Hace rebotar la botella de fernet cada vez que se suman o gastan
        if (iconTransform != null && gameObject.activeInHierarchy)
        {
            if (bounceCoroutine != null) StopCoroutine(bounceCoroutine);
            bounceCoroutine = StartCoroutine(BounceIconRoutine());
        }
    }
    private IEnumerator BounceIconRoutine()
    {
        float duration = 0.2f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Sube hasta 1.3x de tamaño y vuelve a 1.0x
            float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.3f;
            iconTransform.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        iconTransform.localScale = Vector3.one;
    }
}
