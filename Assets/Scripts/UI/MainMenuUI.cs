using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class MainMenuUI : MonoBehaviour
{
    private const string IdCodeScene = "IDCode";
    private const string VolumeKey = "GameVolume";

    private VisualElement mainContainer;
    private VisualElement optionsContainer;
    private VisualElement creditsContainer;

    private Button playButton;
    private Button optionsButton;
    private Button creditsButton;
    private Button quitButton;
    private Button backOptionsButton;
    private Button backCreditsButton;

    private Slider volumeSlider;
    private VisualElement cartelSalir;   // cartel chino de la columna: se sacude antes de salir
    private bool saliendo;
    private MenuAnimaciones animaciones; // hace el zoom a la radio

    private void OnEnable()
    {
        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        animaciones = GetComponent<MenuAnimaciones>();

        mainContainer = Find<VisualElement>(root, "MenuContainer");
        optionsContainer = Find<VisualElement>(root, "OptionsContainer");
        creditsContainer = Find<VisualElement>(root, "CreditsContainer");

        playButton = Find<Button>(root, "playButton");
        optionsButton = Find<Button>(root, "settingsButton");
        creditsButton = Find<Button>(root, "creditsButton");
        quitButton = Find<Button>(root, "quitButton");
        backOptionsButton = Find<Button>(root, "backOptionsButton");
        backCreditsButton = Find<Button>(root, "backCreditsButton");

        volumeSlider = Find<Slider>(root, "volumeSlider");
        cartelSalir = root.Q<VisualElement>("CartelSalir");

        Hook(playButton, PlayGame);
        Hook(optionsButton, OpenOptions);
        Hook(creditsButton, OpenCredits);
        Hook(quitButton, TocarSalir);
        Hook(backOptionsButton, CloseOptions);
        Hook(backCreditsButton, CloseCredits);

        if (volumeSlider != null)
        {
            volumeSlider.lowValue = 0f;
            volumeSlider.highValue = 1f;

            float saved = PlayerPrefs.GetFloat(VolumeKey, 1f);
            volumeSlider.SetValueWithoutNotify(saved);
            AudioListener.volume = saved;

            volumeSlider.RegisterValueChangedCallback(OnVolumeChanged);
        }

        ShowMainMenu();
    }

    private void OnDisable()
    {
        Unhook(playButton, PlayGame);
        Unhook(optionsButton, OpenOptions);
        Unhook(creditsButton, OpenCredits);
        Unhook(quitButton, TocarSalir);
        Unhook(backOptionsButton, CloseOptions);
        Unhook(backCreditsButton, CloseCredits);

        if (volumeSlider != null)
            volumeSlider.UnregisterValueChangedCallback(OnVolumeChanged);

        PlayerPrefs.Save();
    }


    private void PlayGame()
    {
        // Con MenuAnimaciones: zoom a la puerta y transicion a negro antes de cargar la escena
        if (animaciones != null) animaciones.EntrarAPuerta(() => SceneManager.LoadScene(IdCodeScene));
        else SceneManager.LoadScene(IdCodeScene);
    }

    // Al tocar la zona de SALIR: el cartel se sacude (balanceo que se va frenando) y despues se cierra el juego
    private void TocarSalir()
    {
        if (saliendo) return;
        saliendo = true;
        StartCoroutine(SacudirYSalir());
    }

    private IEnumerator SacudirYSalir()
    {
        const float duracion = 0.6f;   // segundos que se sacude
        const float angulo = 8f;       // grados del primer golpe
        const float velocidad = 28f;   // que tan rapido va y viene
        const float frenado = 5f;      // que tan rapido se calma
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float giro = angulo * Mathf.Exp(-frenado * t) * Mathf.Sin(velocidad * t);
            if (cartelSalir != null) cartelSalir.style.rotate = new Rotate(new Angle(giro, AngleUnit.Degree));
            yield return null;
        }
        if (cartelSalir != null) cartelSalir.style.rotate = new Rotate(new Angle(0f, AngleUnit.Degree));
        saliendo = false;
        QuitGame();
    }

    public void QuitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }

    public void Salir()
    {
        Application.Quit();
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
    private void OnVolumeChanged(ChangeEvent<float> evt)
    {
        PlayerPrefs.SetFloat(VolumeKey, evt.newValue);
        AudioListener.volume = evt.newValue;
    }


    // Con MenuAnimaciones: zoom a la radio y despues muestra Opciones
    private void OpenOptions()
    {
        if (animaciones != null) animaciones.EntrarARadio(() => ShowPanel(optionsContainer));
        else ShowPanel(optionsContainer);
    }

    private void CloseOptions()
    {
        if (animaciones != null) animaciones.SalirDeRadio(ShowMainMenu);
        else ShowMainMenu();
    }
    private void OpenCredits()
    {
        if (animaciones != null) animaciones.EntrarATV(() => ShowPanel(creditsContainer));
        else ShowPanel(creditsContainer);
    }

    private void CloseCredits()
    {
        if (animaciones != null) animaciones.SalirDeTV(ShowMainMenu);
        else ShowMainMenu();
    }

    public void ShowMainMenu() => ShowPanel(mainContainer);
    public void HideAll() => ShowPanel(null);

    private void ShowPanel(VisualElement panelToShow)
    {
        SetVisible(mainContainer, panelToShow == mainContainer);
        SetVisible(optionsContainer, panelToShow == optionsContainer);
        SetVisible(creditsContainer, panelToShow == creditsContainer);
    }

    private static void SetVisible(VisualElement element, bool visible)
    {
        if (element != null)
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }


    private T Find<T>(VisualElement root, string elementName) where T : VisualElement
    {
        T element = root.Q<T>(elementName);
        if (element == null)
            Debug.LogError($"[MainMenuUI] No se encontró '{elementName}' en el UXML. Revisa el nombre.", this);
        return element;
    }

    private static void Hook(Button button, Action action)
    {
        if (button != null) button.clicked += action;
    }

    private static void Unhook(Button button, Action action)
    {
        if (button != null) button.clicked -= action;
    }
}