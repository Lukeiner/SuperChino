using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

// SALA - PANTALLA (escena IDCode)
// Es la parte que se ve de la sala, hecha con UI Toolkit (Sala.uxml y Sala.uss).
// Tiene dos partes:
//   MenuLobby  = las dos notas: crear una sala o unirse con un codigo
//   SalaPanel  = la sala con las 4 polaroids de los jugadores, el boton de listo y el de iniciar
//
// Lo de red NO esta aca: todo lo hace LobbyConnection (el script de Lucas, en el objeto "Red").
// Este script solo llama a sus funciones (CrearSala, UnirseConCodigo, MarcarReady, IniciarPartida, DejarSala)
// y escucha sus avisos (SalaActualizada, PartidaIniciada, SalaCerrada) para redibujar la pantalla.
[RequireComponent(typeof(UIDocument))]
public class SalaUI : MonoBehaviour
{
    [Header("Red (si queda vacio lo busca solo)")]
    [SerializeField] private LobbyConnection lobby;

    [Header("Fotos de las polaroids (Resources/Emojis/emoji_[nombre])")]
    [SerializeField] private string[] fotos = { "risa", "sospecha", "susto", "sombrero" };

    private const string EscenaMenu = "MainMenu";
    private const int LargoCodigo = 6;   // los codigos de sala de Unity tienen 6 letras

    // partes de la pantalla
    private VisualElement contenido, menuLobby, salaPanel, postIt, volver, dejar;
    private Button crearSala, unirse, ready, iniciar;
    private TextField inputCodigo;
    private Label textoEstado, textoJoinCode;
    private readonly Label[] casillas = new Label[LargoCodigo];
    private readonly VisualElement[] polaroids = new VisualElement[4];

    private bool estoyListo;   // si yo ya marque listo
    private bool ocupado;      // mientras espera una respuesta de internet, no deja tocar otra cosa
    private bool escribiendo;  // si el teclado esta abierto en el campo del codigo
    private Font fuenteMano;   // la letra a mano de la votacion

    private void OnEnable()
    {
        if (lobby == null) lobby = FindAnyObjectByType<LobbyConnection>();
        if (lobby == null) Debug.LogError("[SalaUI] No encontre LobbyConnection en la escena", this);

        VisualElement root = GetComponent<UIDocument>().rootVisualElement;
        contenido = root.Q("Contenido");
        menuLobby = root.Q("MenuLobby");
        salaPanel = root.Q("SalaPanel");
        postIt = root.Q("PostIt");
        textoEstado = root.Q<Label>("TextoEstado");
        textoJoinCode = root.Q<Label>("TextoJoinCode");
        volver = root.Q("Volver");
        dejar = root.Q("Dejar");
        crearSala = root.Q<Button>("CrearSala");
        unirse = root.Q<Button>("Unirse");
        ready = root.Q<Button>("Ready");
        iniciar = root.Q<Button>("Iniciar");
        inputCodigo = root.Q<TextField>("InputCodigo");

        // las 6 casillas del codigo y las 4 polaroids
        root.Query<Label>(className: "casilla").ToList().CopyTo(0, casillas, 0, LargoCodigo);
        for (int i = 0; i < polaroids.Length; i++) polaroids[i] = root.Q("Jugador" + (i + 1));

        // le pongo la letra a mano a todos los textos que tienen la clase "txt-mano"
        fuenteMano = Resources.Load<Font>("Votacion/fuente_mano");
        if (fuenteMano != null)
            root.Query<Label>(className: "txt-mano").ForEach(l => l.style.unityFontDefinition = FontDefinition.FromFont(fuenteMano));

        // botones
        crearSala.clicked += AlCrearSala;
        unirse.clicked += AlUnirse;
        ready.clicked += AlTocarListo;
        iniciar.clicked += AlIniciar;
        volver.RegisterCallback<ClickEvent>(AlVolver);
        dejar.RegisterCallback<ClickEvent>(AlDejar);

        // campo del codigo: cada vez que escribis, se actualizan las casillas
        inputCodigo.maxLength = LargoCodigo;
        inputCodigo.RegisterValueChangedCallback(AlEscribirCodigo);
        inputCodigo.RegisterCallback<FocusInEvent>(_ => { escribiendo = true; DibujarCasillas(); });
        inputCodigo.RegisterCallback<FocusOutEvent>(_ => { escribiendo = false; DibujarCasillas(); });
        // con Enter tambien se une (en la compu)
        inputCodigo.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) AlUnirse(); }, TrickleDown.TrickleDown);

        // avisos de la red (LobbyConnection)
        if (lobby != null)
        {
            lobby.SalaActualizada += DibujarSala;
            lobby.PartidaIniciada += AlEmpezarPartida;
            lobby.SalaCerrada += AlCerrarseLaSala;
        }

        root.RegisterCallback<GeometryChangedEvent>(_ => Ajustar(root));
        MostrarMenu("Creá una sala o entrá con un código");
        DibujarCasillas();
    }

    private void OnDisable()
    {
        if (crearSala != null) crearSala.clicked -= AlCrearSala;
        if (unirse != null) unirse.clicked -= AlUnirse;
        if (ready != null) ready.clicked -= AlTocarListo;
        if (iniciar != null) iniciar.clicked -= AlIniciar;
        if (lobby != null)
        {
            lobby.SalaActualizada -= DibujarSala;
            lobby.PartidaIniciada -= AlEmpezarPartida;
            lobby.SalaCerrada -= AlCerrarseLaSala;
        }
    }

    // ---------- CAMBIAR DE PANTALLA ----------

    // muestra las dos notas (crear / unirse)
    private void MostrarMenu(string aviso)
    {
        menuLobby.RemoveFromClassList("oculto");
        salaPanel.AddToClassList("oculto");
        estoyListo = false;
        Avisar(aviso);
    }

    // muestra la sala con los jugadores
    private void MostrarSala()
    {
        menuLobby.AddToClassList("oculto");
        salaPanel.RemoveFromClassList("oculto");
        estoyListo = false;
        textoJoinCode.text = "SALA  " + lobby.JoinCode;   // el codigo para pasarle a los amigos
        Avisar("Pasale el código a tus amigos");
        DibujarSala();
    }

    // escribe en el post-it (si el texto esta vacio, el post-it se esconde)
    private void Avisar(string texto)
    {
        textoEstado.text = texto;
        postIt.EnableInClassList("oculto", string.IsNullOrEmpty(texto));
    }

    // ---------- MENU LOBBY ----------

    private async void AlCrearSala()
    {
        if (ocupado || lobby == null) return;
        Ocupar(true);
        Avisar("Abriendo el local...");
        string codigo = await lobby.CrearSala(4);   // RED: crea la sala (Lobby de Unity) para 4 jugadores
        if (this == null) return;                    // por si se cerro la escena mientras esperaba
        Ocupar(false);

        if (codigo == null) { Avisar("No se pudo crear la sala. Probá de nuevo"); return; }
        MostrarSala();
    }

    private async void AlUnirse()
    {
        if (ocupado || lobby == null) return;
        string codigo = inputCodigo.value;
        if (codigo.Length < LargoCodigo) { Avisar("El código tiene " + LargoCodigo + " letras"); return; }

        Ocupar(true);
        Avisar("Entrando...");
        bool ok = await lobby.UnirseConCodigo(codigo);   // RED: entra a la sala con ese codigo
        if (this == null) return;
        Ocupar(false);

        if (!ok) { Avisar("No se pudo entrar. ¿El código está bien?"); return; }
        MostrarSala();
    }

    // vuelve al menu principal
    private void AlVolver(ClickEvent e)
    {
        if (ocupado) return;
        SceneManager.LoadScene(EscenaMenu);
    }

    // el codigo: lo paso a mayusculas, saco lo que no sea letra o numero y actualizo las casillas
    private void AlEscribirCodigo(ChangeEvent<string> e)
    {
        string limpio = "";
        foreach (char c in e.newValue.ToUpperInvariant())
            if (char.IsLetterOrDigit(c) && limpio.Length < LargoCodigo) limpio += c;
        if (limpio != e.newValue) inputCodigo.SetValueWithoutNotify(limpio);
        DibujarCasillas();
    }

    // pone cada letra en su casilla y marca en rojo la casilla donde va la proxima letra
    private void DibujarCasillas()
    {
        string codigo = inputCodigo.value ?? "";
        for (int i = 0; i < casillas.Length; i++)
        {
            casillas[i].text = i < codigo.Length ? codigo[i].ToString() : "";
            casillas[i].EnableInClassList("casilla-cursor", escribiendo && i == codigo.Length);
        }
    }

    // ---------- SALA PANEL ----------

    // redibuja las 4 polaroids. Se llama cada vez que la red avisa que algo cambio en la sala
    private void DibujarSala()
    {
        if (lobby == null || lobby.SalaActual == null) return;
        var jugadores = lobby.SalaActual.Players;
        string miId = AuthenticationService.Instance.PlayerId;

        for (int i = 0; i < polaroids.Length; i++)
        {
            VisualElement pol = polaroids[i];
            Label nombre = pol.Q<Label>("Nombre");
            VisualElement sello = pol.Q("SelloListo");

            // lugar vacio: foto gris con "?"
            if (i >= jugadores.Count)
            {
                pol.AddToClassList("pol-vacia");
                nombre.text = "esperando...";
                sello.AddToClassList("sello-oculto");
                continue;
            }

            // hay un jugador en este lugar
            var jugador = jugadores[i];
            pol.RemoveFromClassList("pol-vacia");
            pol.Q("Foto").style.backgroundImage = Resources.Load<Texture2D>("Emojis/emoji_" + fotos[i % fotos.Length]);
            nombre.text = "Jugador " + (i + 1) + (jugador.Id == miId ? " <color=#C1121F>(vos)</color>" : "");

            // sello LISTO: con la clase "sello-oculto" esta grande e invisible, al sacarla se "estampa"
            sello.EnableInClassList("sello-oculto", !LobbyConnection.EstaListo(jugador));
        }

        // el boton INICIAR solo lo ve el host (el que creo la sala)
        iniciar.style.display = lobby.EsHost ? DisplayStyle.Flex : DisplayStyle.None;
        ready.text = estoyListo ? "NO ESTOY LISTO" : "ESTOY LISTO";
    }

    private async void AlTocarListo()
    {
        if (ocupado || lobby == null) return;
        Ocupar(true);
        bool ok = await lobby.MarcarReady(!estoyListo);   // RED: le avisa a la sala si estoy listo o no
        if (this == null) return;
        Ocupar(false);
        if (!ok) { Avisar("No se pudo avisar. Probá de nuevo"); return; }

        estoyListo = !estoyListo;
        Avisar(estoyListo ? "Esperando a los demás..." : "Pasale el código a tus amigos");
        DibujarSala();
    }

    private async void AlIniciar()
    {
        if (ocupado || lobby == null || !lobby.EsHost) return;
        if (!lobby.TodosListos()) { Avisar("Todavía falta que alguien marque listo"); return; }

        Ocupar(true);
        Avisar("Arrancando el turno...");
        bool ok = await lobby.IniciarPartida();   // RED: arranca Relay, el host y cambia a la escena del juego
        if (this == null) return;                  // si salio bien, la escena ya cambio
        Ocupar(false);
        if (!ok) Avisar("No se pudo iniciar. Probá de nuevo");
    }

    // salir de la sala y volver a las dos notas
    private async void AlDejar(ClickEvent e)
    {
        if (ocupado || lobby == null) return;
        Ocupar(true);
        await lobby.DejarSala();   // RED: me saca de la sala
        if (this == null) return;
        Ocupar(false);
        MostrarMenu("Saliste de la sala");
    }

    // avisos de la red
    private void AlEmpezarPartida()
    {
        Ocupar(true);   // ya no se puede tocar nada, la partida esta arrancando
        Avisar("¡Arranca el turno!");
    }

    private void AlCerrarseLaSala()
    {
        Ocupar(false);
        MostrarMenu("La sala se cerró");
    }

    // ---------- AYUDAS ----------

    // mientras espera la red, los botones se ponen medio transparentes y no se pueden tocar
    private void Ocupar(bool si)
    {
        // No uso SetEnabled porque prender y apagar los botones a veces hacia que el proximo toque no cuente.
        // Con la variable "ocupado" alcanza para que no hagan nada, y la clase los pone medio transparentes.
        ocupado = si;
        foreach (Button b in new[] { crearSala, unirse, ready, iniciar }) b.EnableInClassList("boton-ocupado", si);
    }

    // si la pantalla es mas chica que 1920x1080 (por ejemplo una tablet), achico todo para que entre
    private void Ajustar(VisualElement root)
    {
        float w = root.resolvedStyle.width, h = root.resolvedStyle.height;
        if (float.IsNaN(w) || w <= 0 || h <= 0) return;
        float s = Mathf.Min(1f, w / 1920f, h / 1080f);
        contenido.style.scale = new Scale(new Vector3(s, s, 1f));
    }
}
