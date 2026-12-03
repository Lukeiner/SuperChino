using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class TiendaUI : MonoBehaviour
{
    // Esto lo corre Unity solo cuando arranca el juego.
    // Queda escuchando cada vez que se carga una escena.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Instalar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;   // lo saco primero para que no se agregue dos veces
        SceneManager.sceneLoaded += AlCargarEscena;
        AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);   // y lo pruebo con la escena que ya esta abierta
    }

    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        MainMenuUI menu = FindAnyObjectByType<MainMenuUI>();
        if (menu != null && menu.GetComponent<TiendaUI>() == null) menu.gameObject.AddComponent<TiendaUI>();
    }

    // Estos se pueden cambiar desde el Inspector
    [Header("Animaciones")]
    [SerializeField] private float anguloCartel = 2.2f;     // cuanto se balancea el cartel TIENDA (en grados)
    [SerializeField] private float periodoCartel = 4.2f;    // cuantos segundos tarda en ir y volver
    [SerializeField] private float escalaPop = 1.15f;       // cuanto se agranda el boton cuando compras
    [SerializeField] private float duracionPop = 0.25f;     // cuanto dura ese salto

    private const float AnchoRef = 1920f, AltoRef = 1080f;
    private const int Pixel = 6;
    private static readonly Vector2 PosGondola = new Vector2(60f, 215f);   // donde va la gondola en la pantalla
    // Medidas sacadas del dibujo de la gondola (en pixeles del dibujo, antes de agrandarlo):
    private static readonly int[] EstanteArriba = { 12, 50, 88 };    // donde empieza el hueco de cada estante
    private static readonly int[] EstanteAbajo = { 47, 84, 121 };    // donde esta la tabla de cada estante
    private const int AnchoCelda = 40, PasoCelda = 43, CeldaX0 = 2, Columnas = 5;   // ancho de cada lugar, distancia entre lugares, primer lugar, 5 por estante

    // Colores que uso
    private static readonly Color Amarillo = new Color(246 / 255f, 200 / 255f, 109 / 255f);   // el marco del emoji elegido
    private static readonly Color Tinta = new Color(43 / 255f, 26 / 255f, 36 / 255f);         // los numeros de precio
    private static readonly Color Papel = new Color(250 / 255f, 240 / 255f, 220 / 255f);

    // Cada lugar de la gondola: el emoji, la caja que se toca, la etiqueta, la monedita y el precio
    private class Celda { public TiendaDatos.Item item; public VisualElement caja, etiqueta, monedita; public Label precio; }

    // Las partes de la pantalla que despues tengo que cambiar
    private VisualElement root, menuPrincipal, tienda, contenido, cartel, marco;
    private VisualElement fotoEmoji, monedaPrecio, boton, ruedaResaltado;
    private Label nombreSel, precioSel, textoBoton;
    private readonly VisualElement[] digitos = new VisualElement[4];     // los 4 numeros del contador de monedas
    private readonly int[] digitoActual = { -1, -1, -1, -1 };            // que numero muestra cada uno ahora (-1 = ninguno)
    private readonly VisualElement[] lugares = new VisualElement[5];     // los 5 lugares de la rueda chiquita
    private readonly List<Celda> celdas = new List<Celda>();
    private MenuAnimaciones animaciones;
    private Font fuenteMano;                 // la letra a mano de la votacion
    private string seleccionado = "enojo";   // el emoji que esta elegido (arranca con el primero)
    private float pop, temblor, flashRueda;  // las animaciones van de 1 a 0
    private int lugarFlash = -1;             // que lugar de la rueda titila (-1 = la rueda entera)
    private Button abrir;

    // Cuando se activa el script
    private void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        animaciones = GetComponent<MenuAnimaciones>();
        menuPrincipal = root.Q("MenuContainer");
        fuenteMano = Resources.Load<Font>("Votacion/fuente_mano");

        // busco el boton invisible de la ventana del gato (esta en MainMenu.uxml)
        abrir = root.Q<Button>("shopButton");
        if (abrir != null) abrir.clicked += Abrir;
        else Debug.LogWarning("[TiendaUI] Falta el boton 'shopButton' en MainMenu.uxml", this);

        Construir();                       // armo toda la tienda (queda escondida)
        TiendaDatos.Cambio += Refrescar;   // cada vez que cambian los datos, se redibuja
        Refrescar();
    }

    // Cuando se apaga el script, saco todo lo que agregue
    private void OnDisable()
    {
        TiendaDatos.Cambio -= Refrescar;
        if (abrir != null) abrir.clicked -= Abrir;
        if (tienda != null) tienda.RemoveFromHierarchy();
        tienda = null;
        celdas.Clear();
    }

    // ABRIR Y CERRAR
    // Hace zoom a la ventana del gato, igual que la radio y la tele

    private void Abrir()
    {
        if (animaciones != null && animaciones.EnTransicion) return;   // si ya hay una animacion, no hago nada
        Refrescar();
        if (animaciones != null) animaciones.EntrarATienda(tienda, Mostrar);   // hace el zoom y despues muestra la tienda
        else Mostrar();
    }

    // Escondo el menu y muestro la tienda
    private void Mostrar()
    {
        if (menuPrincipal != null) menuPrincipal.style.display = DisplayStyle.None;
        tienda.style.display = DisplayStyle.Flex;
    }

    private void Cerrar()
    {
        if (animaciones != null && animaciones.EnTransicion) return;
        if (animaciones != null) animaciones.SalirDeTienda(tienda, Ocultar);   // zoom para atras y vuelve al menu
        else Ocultar();
    }

    // Escondo la tienda y vuelvo a mostrar el menu
    private void Ocultar()
    {
        tienda.style.display = DisplayStyle.None;
        if (menuPrincipal != null) menuPrincipal.style.display = DisplayStyle.Flex;
    }

    // ARMAR LA PANTALLA
    // Todo se crea por codigo, cada cosa es una "Caja" en una posicion x, y con un ancho y alto

    private void Construir()
    {
        // el fondo de la tienda, ocupa toda la pantalla (el piso se pone con la clase "tienda" del USS)
        tienda = new VisualElement { name = "ShopContainer" };
        tienda.AddToClassList("tienda");
        tienda.style.position = Position.Absolute;
        tienda.style.left = tienda.style.top = tienda.style.right = tienda.style.bottom = 0;
        tienda.style.display = DisplayStyle.None;   // arranca escondida
        root.Add(tienda);

        // todo va adentro de un cuadro de 1920x1080 centrado
        // (en celulares mas anchos sobra piso a los costados)
        contenido = new VisualElement { name = "TiendaContenido", pickingMode = PickingMode.Ignore };
        contenido.style.position = Position.Absolute;
        contenido.style.width = AnchoRef;
        contenido.style.height = AltoRef;
        contenido.style.left = Length.Percent(50);
        contenido.style.top = Length.Percent(50);
        contenido.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));   // lo corro la mitad para que quede centrado
        tienda.Add(contenido);
        tienda.RegisterCallback<GeometryChangedEvent>(_ => Ajustar());   // si cambia el tamaño de la pantalla, lo achico

        // boton de volver (el sello de la pausa con la flecha)
        VisualElement volver = Caja(contenido, "tienda-volver", 40, 30, 130, 130, true);
        volver.RegisterCallback<ClickEvent>(_ => Cerrar());

        // cartel TIENDA (el mismo de las fases). Se cuelga de arriba al medio para que se balancee desde ahi
        cartel = Caja(contenido, "tienda-cartel", 455, -8, 500, 211);
        cartel.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(0));

        const float k = 420f / 1040f;
        VisualElement contador = Caja(contenido, "tienda-contador", 1470, 22, 420, 186);
        Caja(contador, "tienda-moneda", 118 * k, 105 * k, 230 * k, 230 * k);   // la moneda
        for (int i = 0; i < digitos.Length; i++)                               // los 4 numeros, uno al lado del otro
            digitos[i] = Caja(contador, null, (378 + i * 146) * k, 130 * k, 124 * k, 212 * k);

        // la gondola (217x130 pixeles, agrandada x6)
        Caja(contenido, "tienda-gondola", PosGondola.x, PosGondola.y, 217 * Pixel, 130 * Pixel);
        // marco amarillo que muestra que emoji esta elegido (se mueve en Refrescar)
        marco = Caja(contenido, null, 0, 0, AnchoCelda * Pixel - 12, 10);
        marco.style.borderLeftWidth = marco.style.borderRightWidth = marco.style.borderTopWidth = marco.style.borderBottomWidth = 6;
        marco.style.borderLeftColor = marco.style.borderRightColor = marco.style.borderTopColor = marco.style.borderBottomColor = Amarillo;

        // pongo cada emoji de la lista en su lugar de la gondola
        for (int i = 0; i < TiendaDatos.Catalogo.Length; i++)
        {
            int fila = i / Columnas, col = i % Columnas;   // en que estante y en que columna va
            if (fila >= EstanteAbajo.Length) break;        // si hay mas emojis que lugares, no entran
            float x = PosGondola.x + (CeldaX0 + col * PasoCelda) * Pixel;   // donde empieza el lugar (izquierda)
            float arriba = PosGondola.y + EstanteArriba[fila] * Pixel;      // donde empieza el hueco del estante
            float estante = PosGondola.y + EstanteAbajo[fila] * Pixel;      // donde esta la tabla

            Celda c = new Celda { item = TiendaDatos.Catalogo[i] };
            c.caja = Caja(contenido, null, x, arriba, AnchoCelda * Pixel, estante - arriba, true);   // la caja que se toca
            VisualElement emoji = Caja(c.caja, null, (AnchoCelda * Pixel - 150) / 2f, estante - arriba - 174, 150, 150);   // el emoji, centrado y apoyado en la tabla
            emoji.style.backgroundImage = Emoji(c.item.id);
            string id = c.item.id;
            c.caja.RegisterCallback<ClickEvent>(_ => Seleccionar(id));   // al tocarlo, se elige ese emoji

            // la etiqueta de precio, abajo de la tabla, con la monedita y el numero
            c.etiqueta = Caja(contenido, null, x + (AnchoCelda * Pixel - 132) / 2f, estante + 2, 132, 54);
            c.monedita = Caja(c.etiqueta, "tienda-moneda", 10, 10, 34, 34);
            c.precio = Texto(c.etiqueta, "", 36, Tinta);
            c.precio.style.position = Position.Absolute;
            c.precio.style.left = 0; c.precio.style.right = 0; c.precio.style.top = 0; c.precio.style.bottom = 0;
            c.precio.style.unityTextAlign = TextAnchor.MiddleCenter;
            celdas.Add(c);
        }

        // la polaroid de la votacion, con el emoji elegido y su nombre escrito a mano
        Texture2D pol = Resources.Load<Texture2D>("Votacion/polaroid");
        float polAlto = pol != null ? 260f * pol.height / pol.width : 300f;   // el alto sale de la imagen para que no se deforme
        VisualElement polaroid = Caja(contenido, null, 1480, 225, 260, polAlto);
        polaroid.style.backgroundImage = pol;
        polaroid.style.rotate = new Rotate(new Angle(-3f, AngleUnit.Degree));   // un poco torcida
        fotoEmoji = Caja(polaroid, null, 35, 34, 190, 190);
        nombreSel = Texto(polaroid, "", 46, new Color(0.16f, 0.12f, 0.12f), fuenteMano);
        nombreSel.style.position = Position.Absolute;
        nombreSel.style.left = 0; nombreSel.style.right = 0; nombreSel.style.bottom = 18;
        nombreSel.style.unityTextAlign = TextAnchor.MiddleCenter;
        VisualElement chinche = Caja(contenido, null, 1585, 212, 50, 50);   // la chinche que la sostiene
        chinche.style.backgroundImage = Resources.Load<Texture2D>("Votacion/chinche");

        // el precio del emoji elegido
        monedaPrecio = Caja(contenido, "tienda-moneda", 1545, 605, 60, 60);
        precioSel = Texto(contenido, "", 66, Tinta);
        precioSel.style.position = Position.Absolute;
        precioSel.style.left = 1615; precioSel.style.top = 592;

        // el boton de comprar (es el mismo boton de VOTAR)
        Texture2D bt = Resources.Load<Texture2D>("Votacion/boton");
        float btAlto = bt != null ? 380f * bt.height / bt.width : 80f;
        boton = Caja(contenido, null, 1430, 690, 380, btAlto, true);
        boton.style.backgroundImage = bt;
        textoBoton = Texto(boton, "COMPRAR", 46, new Color(1f, 0.98f, 0.94f));
        textoBoton.style.position = Position.Absolute;
        textoBoton.style.left = 0; textoBoton.style.right = 0; textoBoton.style.top = 0; textoBoton.style.bottom = 0;
        textoBoton.style.unityTextAlign = TextAnchor.MiddleCenter;
        boton.RegisterCallback<ClickEvent>(_ => TocarBoton());

        // "Tu rueda": la misma rueda de emojis del juego pero en chiquito.
        // Tocas un lugar y ahi se pone el emoji que tenes elegido.
        Label titulo = Texto(contenido, "Tu rueda", 40, new Color(0.16f, 0.12f, 0.12f), fuenteMano);
        titulo.style.position = Position.Absolute;
        titulo.style.left = 1500; titulo.style.width = 240; titulo.style.top = 780;
        titulo.style.unityTextAlign = TextAnchor.MiddleCenter;
        const float lado = 240f;   // tamaño de la rueda
        VisualElement rueda = Caja(contenido, null, 1500, 830, lado, lado);
        rueda.style.backgroundImage = Resources.Load<Texture2D>("Emojis/rueda_fondo");
        // la porcion roja (arranca invisible, titila cuando pones un emoji)
        ruedaResaltado = Caja(rueda, null, 0, 0, lado, lado);
        ruedaResaltado.style.backgroundImage = Resources.Load<Texture2D>("Emojis/rueda_resaltado");
        ruedaResaltado.style.opacity = 0f;
        VisualElement lineas = Caja(rueda, null, 0, 0, lado, lado);   // las lineas que separan las porciones
        lineas.style.backgroundImage = Resources.Load<Texture2D>("Emojis/rueda_lineas");
        // los 5 lugares van en circulo, uno cada 72 grados (360 / 5)
        for (int i = 0; i < lugares.Length; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;   // el angulo de este lugar
            float t = lado * 0.22f;              // tamaño del emoji
            // con coseno y seno saco el punto en el circulo (el menos en y es porque en la pantalla y crece para abajo)
            float cx = lado / 2f + Mathf.Cos(a) * lado * 0.29f, cy = lado / 2f - Mathf.Sin(a) * lado * 0.29f;
            lugares[i] = Caja(rueda, null, cx - t / 2f, cy - t / 2f, t, t, true);
            int lugar = i;
            lugares[i].RegisterCallback<ClickEvent>(_ => TocarLugar(lugar));
        }
    }

    // Si la pantalla es mas chica que 1920x1080, achico todo para que entre (nunca lo agrando)
    private void Ajustar()
    {
        float w = tienda.resolvedStyle.width, h = tienda.resolvedStyle.height;
        if (float.IsNaN(w) || w <= 0 || h <= 0) return;   // todavia no tiene tamaño
        float s = Mathf.Min(1f, w / AnchoRef, h / AltoRef);
        contenido.style.scale = new Scale(new Vector3(s, s, 1f));
    }

    // LO QUE PASA AL TOCAR

    // Tocaste un emoji de la gondola
    private void Seleccionar(string id)
    {
        seleccionado = id;
        Refrescar();
    }

    // Tocaste el boton de comprar
    private void TocarBoton()
    {
        if (TiendaDatos.Tiene(seleccionado)) { flashRueda = 1f; lugarFlash = -1; return; }   // ya es tuyo: titila la rueda para que sepas donde ponerlo
        if (TiendaDatos.Comprar(seleccionado)) pop = 1f;   // se compro: el boton salta
        else temblor = 1f;                                 // no te alcanzan las monedas: el boton tiembla
    }

    // Tocaste un lugar de la rueda
    private void TocarLugar(int lugar)
    {
        if (!TiendaDatos.Tiene(seleccionado)) { temblor = 1f; return; }   // no lo compraste todavia
        TiendaDatos.PonerEnRueda(lugar, seleccionado);
        lugarFlash = lugar;   // titila ese lugar
        flashRueda = 1f;
    }

    // ACTUALIZAR LA PANTALLA
    // Se llama cada vez que cambia algo (monedas, compras, rueda o el emoji elegido)

    private void Refrescar()
    {
        if (tienda == null) return;

        // contador de monedas: saco cada numero por separado
        // ej: 1250 -> 1, 2, 5, 0. Solo cambio la imagen del numero si es distinto al que ya estaba
        int monedas = Mathf.Clamp(TiendaDatos.Monedas, 0, 9999);   // maximo 9999 porque hay 4 numeros
        for (int i = 0; i < digitos.Length; i++)
        {
            int d = (monedas / (int)Mathf.Pow(10, 3 - i)) % 10;
            if (digitoActual[i] == d) continue;
            if (digitoActual[i] >= 0) digitos[i].RemoveFromClassList("tienda-d" + digitoActual[i]);   // saco la imagen del numero viejo
            digitos[i].AddToClassList("tienda-d" + d);                                                // pongo la del nuevo (tienda-d0 a tienda-d9 en el USS)
            digitoActual[i] = d;
        }

        // etiquetas de la gondola: si es tuyo dice TUYO, si no muestra el precio con la monedita
        string[] rueda = TiendaDatos.Rueda();
        foreach (Celda c in celdas)
        {
            bool tuyo = TiendaDatos.Tiene(c.item.id);
            c.etiqueta.EnableInClassList("tienda-etiqueta", !tuyo);       // etiqueta normal
            c.etiqueta.EnableInClassList("tienda-etiqueta-tuyo", tuyo);   // etiqueta de "ya lo tenes"
            c.monedita.style.display = tuyo ? DisplayStyle.None : DisplayStyle.Flex;
            c.precio.text = tuyo ? "TUYO" : c.item.precio.ToString();
            c.precio.style.color = tuyo ? new Color(1f, 1f, 0.94f) : Tinta;
            c.precio.style.paddingLeft = tuyo ? 0 : 34;   // si hay monedita, corro el numero para que no se pise

            // muevo el marco amarillo al emoji elegido
            if (c.item.id == seleccionado)
            {
                marco.style.left = c.caja.style.left.value.value + 6;
                marco.style.top = c.caja.style.top.value.value + 4;
                marco.style.height = c.caja.style.height.value.value - 12;
            }
        }

        // polaroid y precio del emoji elegido
        TiendaDatos.Item sel = TiendaDatos.Buscar(seleccionado);
        bool loTengo = TiendaDatos.Tiene(seleccionado);
        fotoEmoji.style.backgroundImage = Emoji(seleccionado);
        nombreSel.text = sel.nombre;
        monedaPrecio.style.display = precioSel.style.display = loTengo ? DisplayStyle.None : DisplayStyle.Flex;   // si ya es tuyo no muestro precio
        precioSel.text = sel.precio.ToString();

        // lo que dice el boton
        bool alcanza = TiendaDatos.Monedas >= sel.precio;
        if (!loTengo) textoBoton.text = alcanza ? "COMPRAR" : "FALTAN MONEDAS";
        else textoBoton.text = System.Array.IndexOf(rueda, seleccionado) >= 0 ? "EN TU RUEDA" : "TOCA TU RUEDA";
        boton.style.opacity = (!loTengo && !alcanza) ? 0.6f : 1f;   // medio transparente si no te alcanza

        // los emojis de la rueda chiquita
        for (int i = 0; i < lugares.Length; i++) lugares[i].style.backgroundImage = Emoji(rueda[i]);
    }

    // ANIMACIONES (cada frame)

    private void Update()
    {
#if UNITY_EDITOR
        // Teclas de prueba (SOLO en el editor de Unity, en el celular no existen):
        // F9 = +100 monedas   F10 = reiniciar la tienda (monedas, compras y rueda)
        if (Input.GetKeyDown(KeyCode.F9)) TiendaDatos.Sumar(100);
        if (Input.GetKeyDown(KeyCode.F10)) TiendaDatos.Reiniciar();
#endif
        if (tienda == null || tienda.resolvedStyle.display != DisplayStyle.Flex) return;   // si la tienda esta cerrada no animo nada
        float t = Time.unscaledTime;

        // el cartel se balancea de un lado al otro (con seno va y viene suave)
        cartel.style.rotate = new Rotate(new Angle(anguloCartel * Mathf.Sin(t * 2f * Mathf.PI / periodoCartel), AngleUnit.Degree));

        // el boton salta cuando compras: crece y vuelve a su tamaño
        float s = 1f;
        if (pop > 0f)
        {
            pop = Mathf.Max(0f, pop - Time.unscaledDeltaTime / duracionPop);
            s += (escalaPop - 1f) * Mathf.Sin(pop * Mathf.PI);
        }
        boton.style.scale = new Scale(new Vector3(s, s, 1f));

        // el boton tiembla cuando no alcanzan las monedas (cada vez se mueve menos hasta quedar quieto)
        if (temblor > 0f)
        {
            temblor = Mathf.Max(0f, temblor - Time.unscaledDeltaTime * 2.5f);
            float x = 14f * temblor * Mathf.Sin((1f - temblor) * 40f);
            boton.style.translate = new Translate(x, 0);
        }
        else boton.style.translate = new Translate(0, 0);

        // la rueda titila
        if (flashRueda > 0f)
        {
            flashRueda = Mathf.Max(0f, flashRueda - Time.unscaledDeltaTime * 1.5f);
            if (lugarFlash >= 0)
            {
                // se prende la porcion roja en el lugar donde pusiste el emoji (la giro 72 grados por lugar)
                ruedaResaltado.style.rotate = new Rotate(new Angle(-lugarFlash * 72f, AngleUnit.Degree));
                ruedaResaltado.style.opacity = flashRueda;
            }
            else
            {
                // la rueda entera late un poco (cuando tocas el boton de algo que ya es tuyo)
                ruedaResaltado.style.opacity = 0f;
                float r = 1f + 0.08f * Mathf.Sin(flashRueda * Mathf.PI * 3f);
                lugares[0].parent.style.scale = new Scale(new Vector3(r, r, 1f));
            }
        }
        else ruedaResaltado.style.opacity = 0f;
    }

    // AYUDAS 
    // Funciones chiquitas que uso muchas veces para no repetir codigo

    // Carga la imagen de un emoji por su nombre (Resources/Emojis/emoji_[nombre].png)
    private static StyleBackground Emoji(string id)
    {
        Texture2D tex = Resources.Load<Texture2D>("Emojis/emoji_" + id);
        return tex != null ? new StyleBackground(tex) : new StyleBackground(StyleKeyword.None);
    }

    // Crea una caja en la posicion x, y con ancho w y alto h, adentro de "padre".
    // "clase" es la clase del USS que le pone la imagen. "tocable" dice si se puede tocar o no.
    private static VisualElement Caja(VisualElement padre, string clase, float x, float y, float w, float h, bool tocable = false)
    {
        VisualElement e = new VisualElement { pickingMode = tocable ? PickingMode.Position : PickingMode.Ignore };
        if (!string.IsNullOrEmpty(clase)) e.AddToClassList(clase);
        e.style.position = Position.Absolute;
        e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);   // la imagen entra entera sin deformarse
        padre.Add(e);
        return e;
    }

    // Crea un texto con tamaño, color y (si quiero) una letra distinta
    private static Label Texto(VisualElement padre, string texto, float tam, Color color, Font fuente = null)
    {
        Label l = new Label(texto) { pickingMode = PickingMode.Ignore };
        l.AddToClassList("tienda-txt");
        l.style.fontSize = tam;
        l.style.color = color;
        l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
        l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
        if (fuente != null) l.style.unityFontDefinition = FontDefinition.FromFont(fuente);
        padre.Add(l);
        return l;
    }
}
