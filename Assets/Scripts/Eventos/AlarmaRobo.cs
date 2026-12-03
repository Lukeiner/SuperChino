using UnityEngine;
using UnityEngine.UIElements;
using Unity.Netcode;
using System.Collections;

// ALARMA DE ROBO
// Cuando el ladron roba algo, el servidor avisa a todos y aparece la alarma 3 segundos:
// dos sirenas (el gif con su fondo blanco, a proposito para que choque), la frase con letras de colores
// y la pantalla que parpadea en rojo.
//   - Los empleados ven "¡¡ROBO!! robaron algo... ¡busquen al ladron!"
//   - El ladron ve "¡¡UPS!! te escucharon... ¡disimula!"
// Las imagenes estan en Resources/Alarma (cuadros sueltos de los gifs, porque Unity no reproduce gifs).
// La parte de red es la misma de antes: AvisarRobo (solo servidor) -> AlarmaRoboRpc (a todos).
public class AlarmaRobo : NetworkBehaviour
{
    public static AlarmaRobo Instance;
    [SerializeField] private float duracion = 3f;

    [Header("Animacion")]
    [SerializeField] private float tiempoCuadroSirena = 0.06f;   // el gif de la sirena va a 60 ms por cuadro
    [SerializeField] private float tiempoCuadroFrase = 0.12f;    // las letras "hierven" mas lento
    [SerializeField] private float tiempoParpadeo = 0.12f;       // el rojo de fondo prende y apaga

    private const int CuadrosSirena = 7, CuadrosFrase = 4;

    private Texture2D[] sirena;
    private Texture2D[] fraseRobo, fraseUps;
    private VisualElement capa, rojo, sirenaIzq, sirenaDer, frase;
    private Coroutine mostrando;

    private void Awake()
    {
        Instance = this;

        // cargo todos los cuadros una sola vez
        sirena = Cargar("Alarma/sirena_", CuadrosSirena);
        fraseRobo = Cargar("Alarma/frase_robo_", CuadrosFrase);
        fraseUps = Cargar("Alarma/frase_ups_", CuadrosFrase);
    }

    public void AvisarRobo()
    {
        // solo el servidor puede hacer sonar la alarma
        if (!IsServer) return;
        AlarmaRoboRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void AlarmaRoboRpc()
    {
        // si ya estaba sonando, la reinicio
        if (mostrando != null) StopCoroutine(mostrando);
        mostrando = StartCoroutine(MostrarAlarma());
    }

    private IEnumerator MostrarAlarma()
    {
        if (!Armar()) yield break;

        Texture2D[] cuadrosFrase = SoyLadron() ? fraseUps : fraseRobo;
        capa.style.display = DisplayStyle.Flex;

        float t = 0f;
        while (t < duracion)
        {
            // que cuadro toca ahora en cada animacion
            Texture2D s = sirena[(int)(t / tiempoCuadroSirena) % sirena.Length];
            sirenaIzq.style.backgroundImage = s;
            sirenaDer.style.backgroundImage = s;
            frase.style.backgroundImage = cuadrosFrase[(int)(t / tiempoCuadroFrase) % cuadrosFrase.Length];

            // el rojo de fondo parpadea: fuerte, suave, fuerte, suave...
            rojo.style.opacity = ((int)(t / tiempoParpadeo)) % 2 == 0 ? 0.35f : 0.12f;

            t += Time.unscaledDeltaTime;
            yield return null;
        }

        capa.style.display = DisplayStyle.None;
        mostrando = null;
    }

    private bool SoyLadron()
    {
        var jugador = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (jugador == null) return false;
        var identidad = jugador.GetComponent<PlayerIdentity>();
        return identidad != null && identidad.IsLadron();
    }

    // Armo la alarma encima del HUD (UI Toolkit). Se hace una sola vez.
    private bool Armar()
    {
        if (capa != null && capa.panel != null) return true;

        HUDUI hud = FindAnyObjectByType<HUDUI>();
        if (hud == null) { Debug.LogWarning("[AlarmaRobo] No encontre el HUD"); return false; }
        VisualElement raiz = hud.GetComponent<UIDocument>().rootVisualElement;

        // capa que tapa toda la pantalla (no bloquea los toques, se puede seguir jugando)
        capa = new VisualElement { name = "AlarmaRobo", pickingMode = PickingMode.Ignore };
        capa.style.position = Position.Absolute;
        capa.style.left = capa.style.top = capa.style.right = capa.style.bottom = 0;
        capa.style.display = DisplayStyle.None;

        // fondo rojo que parpadea
        rojo = Caja(capa, 0, 0, 0, 0);
        rojo.style.right = 0; rojo.style.bottom = 0;
        rojo.style.width = StyleKeyword.Auto; rojo.style.height = StyleKeyword.Auto;
        rojo.style.backgroundColor = Color.red;

        // todo lo demas va en un cuadro de 1920x1080 centrado (igual que la tienda y la sala)
        VisualElement centro = Caja(capa, 0, 0, 1920, 1080);
        centro.style.left = Length.Percent(50);
        centro.style.top = Length.Percent(50);
        centro.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));

        // las dos sirenas arriba, con su fondo blanco del gif
        sirenaIzq = Caja(centro, 230, 60, 360, 360);
        sirenaDer = Caja(centro, 1920 - 230 - 360, 60, 360, 360);
        sirenaIzq.style.rotate = new Rotate(new Angle(-4f, AngleUnit.Degree));
        sirenaDer.style.rotate = new Rotate(new Angle(4f, AngleUnit.Degree));

        // la frase con letras de colores (1200x400)
        frase = Caja(centro, 360, 520, 1200, 400);

        raiz.Add(capa);
        return true;
    }

    // crea una caja en la posicion x, y con ancho w y alto h (sin bloquear toques)
    private static VisualElement Caja(VisualElement padre, float x, float y, float w, float h)
    {
        VisualElement e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.style.position = Position.Absolute;
        e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        e.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
        padre.Add(e);
        return e;
    }

    // carga los cuadros "ruta0", "ruta1"... de Resources
    private static Texture2D[] Cargar(string ruta, int cantidad)
    {
        Texture2D[] cuadros = new Texture2D[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            cuadros[i] = Resources.Load<Texture2D>(ruta + i);
            if (cuadros[i] == null) Debug.LogWarning("[AlarmaRobo] Falta la imagen Resources/" + ruta + i);
        }
        return cuadros;
    }
}
