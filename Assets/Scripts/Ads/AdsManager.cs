using System;
using UnityEngine;
using UnityEngine.Advertisements;

public class AdsManager : MonoBehaviour, IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
{
    public static AdsManager Instance { get; private set; }

    public event Action OnAdFinished;

    [Header("IDs del Unity Dashboard")]
    [SerializeField] private string androidGameId = "800461626";
    [SerializeField] private string interstitialAdUnitId = "BP_Interstitial_Android";
    [SerializeField] private bool testMode = true;

    private bool isAdLoaded = false;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAds();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    public void InitializeAds()
    {
        if (Advertisement.isInitialized)
        {
            LoadInterstitialAd();
            return;
        }

        if (Advertisement.isSupported)
        {
            Advertisement.Initialize(androidGameId, testMode, this);
        }
    }
    public void OnInitializationComplete()
    {
        Debug.Log("[ADS] Inicializado correctamente.");
        LoadInterstitialAd();
    }
    public void OnInitializationFailed(UnityAdsInitializationError error, string message)
    {
        Debug.LogError($"[ADS] Error al inicializar: {error} - {message}");
    }

    public void LoadInterstitialAd()
    {
        isAdLoaded = false;
        Advertisement.Load(interstitialAdUnitId, this);
    }

    public void OnUnityAdsAdLoaded(string adUnitId)
    {
        if (adUnitId == interstitialAdUnitId)
        {
            isAdLoaded = true;
            Debug.Log("[ADS] Anuncio listo en memoria.");
        }
    }

    public void OnUnityAdsFailedToLoad(string adUnitId, UnityAdsLoadError error, string message)
    {
        Debug.LogWarning($"[ADS] Falló carga ({error}): {message}. Reintentando en 3s...");
        isAdLoaded = false;
        Invoke(nameof(LoadInterstitialAd), 3f);
    }

    public void ShowInterstitialAd()
    {
        if (isAdLoaded)
        {
            isAdLoaded = false; // Marcamos como consumido antes de mostrar
            Advertisement.Show(interstitialAdUnitId, this);
        }
        else
        {
            Debug.Log("[ADS] No había anuncio cargado. Liberando flujo y recargando...");
            LoadInterstitialAd();
            OnAdFinished?.Invoke(); // No trabamos la tarjeta de rol si no hay anuncio
        }
    }

    public void OnUnityAdsShowComplete(string adUnitId, UnityAdsShowCompletionState showCompletionState)
    {
        Invoke(nameof(LoadInterstitialAd), 0.5f);
        OnAdFinished?.Invoke();
    }

    public void OnUnityAdsShowFailure(string adUnitId, UnityAdsShowError error, string message)
    {
        Invoke(nameof(LoadInterstitialAd), 0.5f);
        OnAdFinished?.Invoke();
    }

    public void OnUnityAdsShowStart(string adUnitId) { }
    public void OnUnityAdsShowClick(string adUnitId) { }

}
