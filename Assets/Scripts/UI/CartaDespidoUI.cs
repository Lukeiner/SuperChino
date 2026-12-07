using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// CARTA DE DESPIDO
// Es la pantalla que ve el jugador que echaron en la votacion (siendo inocente).
// Reemplaza al panel gris "Te echaron" que estaba hecho con la UI vieja.
// Reutiliza: el papel blanco de la sala, la polaroid y el sello DESPEDIDO de la votacion,
// y las capas del personaje (con la ropa de su puesto).
//
// Se agrega sola al HUD cuando carga la escena (no hay que tocar la escena).
// La muestra VotingUI.ShowEliminatedGameOver() y la esconde DiarioUI cuando aparece el diario.
// No es de red: cada celular muestra su propia carta.
public class CartaDespidoUI : MonoBehaviour
{
    public static CartaDespidoUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Instalar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    // busco el HUD y le pego este script (si no lo tiene ya)
    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        HUDUI hud = FindAnyObjectByType<HUDUI>();
        if (hud != null && hud.GetComponent<CartaDespidoUI>() == null) hud.gameObject.AddComponent<CartaDespidoUI>();
    }

    [Header("Animacion")]
    [SerializeField] private float esperaSello = 0.7f;      // cuanto tarda en caer el sello despues de aparecer la carta
    [SerializeField] private float duracionSello = 0.18f;   // lo que dura el golpe del sello

    // medidas de la polaroid de la votacion (en px del dibujo)
    const float PolAncho = 255f, PolAlto = 306f;
    const float FotoX = 24f, FotoY = 33f, FotoAncho = 201f, FotoAlto = 173f;
    const float CapaAncho = 286f, CapaAlto = 232f;   // las capas del personaje miden 286x232

    static readonly Color Tinta = new Color32(40, 30, 30, 255);
    static readonly Color TintaGris = new Color32(110, 90, 90, 255);
    static readonly Color TintaAzul = new Color32(35, 45, 110, 255);
    static readonly Color Rojo = new Color32(193, 18, 31, 255);

    private VisualElement capa, contenido, foto, sello;
    private Label nombre, puesto;
    private Font fuenteMano;
    private float tiempo = -1f;   // segundos desde que aparecio la carta (-1 = escondida)

    private void Awake() { Instance = this; }

    private void OnEnable()
    {
        fuenteMano = Resources.Load<Font>("Votacion/fuente_mano");
        Armar();
    }

    private void OnDisable()
    {
        if (capa != null) capa.RemoveFromHierarchy();
        capa = null;
    }

    // ---------- MOSTRAR Y ESCONDER ----------

    public void Mostrar()
    {
        if (capa == null) Armar();
        if (capa == null) return;

        // datos del jugador local: su numero y su puesto
        ulong miId = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId : 0;
        string ropa = RopaDe(miId);
        nombre.text = $"Jugador {miId + 1} (vos)";
        puesto.text = char.ToUpper(ropa[0]) + ropa.Substring(1);
        ArmarFoto(ropa);

        capa.style.display = DisplayStyle.Flex;
        capa.style.opacity = 0f;
        sello.style.opacity = 0f;
        tiempo = 0f;
    }

    public void Ocultar()
    {
        tiempo = -1f;
        if (capa != null) capa.style.display = DisplayStyle.None;
    }

    // ---------- ARMAR LA PANTALLA ----------
    // todo en un cuadro de 1920x1080 centrado, como la tienda y la sala

    private void Armar()
    {
        UIDocument doc = GetComponent<UIDocument>();
        if (doc == null || doc.rootVisualElement == null) return;

        // fondo oscuro: se sigue viendo la partida atras
        capa = new VisualElement { name = "CartaDespido", pickingMode = PickingMode.Ignore };
        capa.style.position = Position.Absolute;
        capa.style.left = capa.style.top = capa.style.right = capa.style.bottom = 0;
        capa.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
        capa.style.display = DisplayStyle.None;
        doc.rootVisualElement.Add(capa);

        contenido = Caja(capa, 0, 0, 1920, 1080);
        contenido.style.left = Length.Percent(50);
        contenido.style.top = Length.Percent(50);
        contenido.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

        // el papel blanco (el mismo de la sala)
        VisualElement papel = Caja(contenido, 410, 110, 1100, 860);
        papel.style.backgroundImage = Resources.Load<Texture2D>("Despido/papel");
        papel.style.rotate = new Rotate(new Angle(1.5f, AngleUnit.Degree));

        Texto(papel, "SUPER CHINO", 0, 55, 1100, 80, 64, Rojo, TextAnchor.MiddleCenter);
        Texto(papel, "Carta de despido", 0, 120, 1100, 90, 72, Tinta, TextAnchor.MiddleCenter);
        VisualElement linea = Caja(papel, 120, 210, 860, 4);
        linea.style.backgroundColor = Tinta;

        // la polaroid con el personaje (en gris, como foto vieja)
        float esc = 300f / PolAncho;
        VisualElement pol = Caja(papel, 110, 250, PolAncho * esc, PolAlto * esc);
        pol.style.backgroundImage = Resources.Load<Texture2D>("Votacion/polaroid");
        pol.style.rotate = new Rotate(new Angle(-4f, AngleUnit.Degree));
        foto = Caja(pol, FotoX * esc, FotoY * esc, FotoAncho * esc, FotoAlto * esc);
        foto.style.overflow = Overflow.Hidden;
        foto.style.backgroundColor = (Color)new Color32(120, 120, 115, 255);

        // los datos (a la derecha de la foto)
        Texto(papel, "Nombre:", 480, 285, 170, 60, 46, TintaGris);
        nombre = Texto(papel, "", 650, 285, 420, 60, 46, TintaAzul);
        Texto(papel, "Puesto:", 480, 347, 170, 60, 46, TintaGris);
        puesto = Texto(papel, "", 650, 347, 420, 60, 46, TintaAzul);
        Texto(papel, "Motivo:", 480, 409, 170, 60, 46, TintaGris);
        Texto(papel, "tus compañeros\ndesconfiaron de vos", 650, 409, 420, 120, 46, TintaAzul);
        Texto(papel, "Ya no podés moverte,\npero podés mirar cómo\ntermina el turno.", 480, 570, 560, 180, 42, Tinta);

        // el sello DESPEDIDO (entra grande y se "estampa")
        sello = Caja(contenido, 1180, 600, 520, 300);
        sello.style.backgroundImage = Resources.Load<Texture2D>("Votacion/sello_despedido");
        sello.style.rotate = new Rotate(new Angle(14f, AngleUnit.Degree));
        sello.style.opacity = 0f;
    }

    // la foto: las capas del personaje con la ropa de su puesto, un poco grises
    private void ArmarFoto(string ropa)
    {
        foto.Clear();
        float w = foto.style.width.value.value, h = foto.style.height.value.value;
        float k = w / CapaAncho * 1.15f;
        float cw = CapaAncho * k, ch = CapaAlto * k;
        foreach (string capaNombre in new[] { "pies", "cuerpo", $"ropa_{ropa}_frente", "cara_1", $"gorro_{ropa}" })
        {
            Texture2D t = Resources.Load<Texture2D>("Personaje/" + capaNombre);
            if (t == null) continue;
            VisualElement c = Caja(foto, (w - cw) / 2f, (h - ch) / 2f + 8f, cw, ch);
            c.style.backgroundImage = t;
            c.style.unityBackgroundImageTintColor = new Color(0.78f, 0.78f, 0.78f);   // gris de foto vieja
        }
    }

    // ---------- ANIMACION ----------

    private void Update()
    {
        if (tiempo < 0f || capa == null) return;
        tiempo += Time.unscaledDeltaTime;

        // la carta aparece de a poco
        capa.style.opacity = Mathf.Clamp01(tiempo / 0.3f);

        // el sello cae: arranca grande e invisible y termina en su tamaño
        float s = Mathf.Clamp01((tiempo - esperaSello) / duracionSello);
        sello.style.opacity = s;
        float escala = Mathf.Lerp(1.6f, 1f, s);
        sello.style.scale = new Scale(new Vector3(escala, escala, 1f));
    }

    // ---------- AYUDAS ----------

    // el puesto del jugador en minusculas ("limpieza", "repositor", "cajero"), como se llaman las capas de ropa
    private static string RopaDe(ulong id)
    {
        NetworkObject obj = TableroVotacionUI.BuscarJugador(id);
        PlayerIdentity ident = obj != null ? obj.GetComponent<PlayerIdentity>() : null;
        return ident != null ? ident.CurrentRole.ToString().ToLowerInvariant() : "repositor";
    }

    // crea una caja en x, y con ancho w y alto h (sin bloquear toques)
    private static VisualElement Caja(VisualElement padre, float x, float y, float w, float h)
    {
        VisualElement e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.style.position = Position.Absolute;
        e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        padre.Add(e);
        return e;
    }

    // crea un texto con la letra a mano
    private Label Texto(VisualElement padre, string texto, float x, float y, float w, float h, float tam, Color color, TextAnchor alineado = TextAnchor.UpperLeft)
    {
        Label l = new Label(texto) { pickingMode = PickingMode.Ignore };
        l.style.position = Position.Absolute;
        l.style.left = x; l.style.top = y; l.style.width = w; l.style.height = h;
        l.style.fontSize = tam;
        l.style.color = color;
        l.style.unityTextAlign = alineado;
        l.style.whiteSpace = WhiteSpace.Normal;
        l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
        l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
        if (fuenteMano != null) l.style.unityFontDefinition = FontDefinition.FromFont(fuenteMano);
        padre.Add(l);
        return l;
    }
}
