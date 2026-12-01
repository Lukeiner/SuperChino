using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>
/// Botón táctil de INTERACTUAR (sello de oferta con la mano, dibujo de Leo).
/// Va abajo a la derecha del HUD y hace lo mismo que la tecla E:
///   - Rojo: hay un objeto cerca que podés usar (tarea de tu rol, o algo para robar si sos el ladrón).
///   - Gris: no hay nada cerca, o lo que hay no es para vos.
///   - Solo aparece en la fase de tareas.
/// Mientras dura la interacción (los segundos que tarda la tarea o el robo) el sello late despacio.
///
/// Se agrega solo al objeto del HUD cuando carga la escena: no hay que tocar la escena.
/// Imágenes en Assets/Resources/HUD (boton_interactuar y boton_interactuar_off, 440x440).
/// No es de red: solo le avisa a PlayerInteraction del jugador local, que es el que manda el RPC al servidor.
/// </summary>
public class BotonInteractuarUI : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Instalar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        HUDUI hud = FindAnyObjectByType<HUDUI>();
        if (hud != null && hud.GetComponent<BotonInteractuarUI>() == null) hud.gameObject.AddComponent<BotonInteractuarUI>();
    }

    [Header("Tamaño y lugar (px de la pantalla de referencia 1920x1080)")]
    [SerializeField] private float tamano = 230f;
    [SerializeField] private float margenDerecha = 60f;
    [SerializeField] private float margenAbajo = 50f;

    [Header("Animación")]
    [SerializeField] private float escalaAlActivarse = 1.15f;   // "pop" cuando aparece algo para usar
    [SerializeField] private float velocidadLatido = 6f;        // mientras dura la tarea o el robo
    [SerializeField] private float fuerzaLatido = 0.06f;

    private Button boton;
    private Texture2D imgOn, imgOff;
    private bool estabaActivo;
    private float pop;          // 1 -> 0, para el "pop"
    private bool apretado;

    private void OnEnable()
    {
        imgOn = Resources.Load<Texture2D>("HUD/boton_interactuar");
        imgOff = Resources.Load<Texture2D>("HUD/boton_interactuar_off");
        Armar();
    }

    private void OnDisable()
    {
        if (boton != null) boton.RemoveFromHierarchy();
        boton = null;
    }

    private void Armar()
    {
        UIDocument doc = GetComponent<UIDocument>();
        if (doc == null || doc.rootVisualElement == null) return;
        VisualElement raiz = doc.rootVisualElement.Q<VisualElement>("HUDRoot") ?? doc.rootVisualElement;

        boton = new Button { name = "BotonInteractuar", text = "" };
        boton.style.position = Position.Absolute;
        boton.style.right = margenDerecha;
        boton.style.bottom = margenAbajo;
        boton.style.width = tamano;
        boton.style.height = tamano;
        boton.style.marginLeft = boton.style.marginRight = boton.style.marginTop = boton.style.marginBottom = 0;
        boton.style.paddingLeft = boton.style.paddingRight = boton.style.paddingTop = boton.style.paddingBottom = 0;
        boton.style.borderLeftWidth = boton.style.borderRightWidth = boton.style.borderTopWidth = boton.style.borderBottomWidth = 0;
        boton.style.backgroundColor = new Color(0, 0, 0, 0);
        boton.style.backgroundImage = new StyleBackground(imgOff);
        boton.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        boton.style.display = DisplayStyle.None;

        // Se hunde al tocarlo (igual que la pausa)
        boton.RegisterCallback<PointerDownEvent>(_ => apretado = true, TrickleDown.TrickleDown);
        boton.RegisterCallback<PointerUpEvent>(_ => apretado = false);
        boton.RegisterCallback<PointerLeaveEvent>(_ => apretado = false);
        boton.clicked += AlTocar;

        raiz.Add(boton);
    }

    private void AlTocar()
    {
        if (PlayerInteraction.Local != null) PlayerInteraction.Local.PresionarInteractuar();
    }

    private void Update()
    {
        if (boton == null) { Armar(); if (boton == null) return; }

        PlayerInteraction jugador = PlayerInteraction.Local;
        bool mostrar = jugador != null && jugador.EnFaseDeTareas && RoundManager.Instance != null;
        boton.style.display = mostrar ? DisplayStyle.Flex : DisplayStyle.None;
        if (!mostrar) { estabaActivo = false; return; }

        bool interactuando = jugador.Interactuando;
        bool activo = interactuando || jugador.PuedeInteractuarAhora();

        if (activo != estabaActivo)
        {
            boton.style.backgroundImage = new StyleBackground(activo ? imgOn : imgOff);
            if (activo && !interactuando) pop = 1f;
            estabaActivo = activo;
        }

        float escala = 1f;
        if (pop > 0f)
        {
            pop = Mathf.Max(0f, pop - Time.unscaledDeltaTime * 5f);
            escala += (escalaAlActivarse - 1f) * Mathf.Sin(pop * Mathf.PI);
        }
        if (interactuando) escala += Mathf.Sin(Time.unscaledTime * velocidadLatido) * fuerzaLatido;
        if (apretado) escala *= 0.9f;

        boton.style.scale = new Scale(new Vector3(escala, escala, 1f));
    }
}
