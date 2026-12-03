using System;
using System.Collections.Generic;
using UnityEngine;

// TIENDA - DATOS
// Aca se guarda todo lo de la tienda: las monedas, los emojis que compraste
// y los 5 emojis que tenes puestos en la rueda.
// Se guarda en el celular con PlayerPrefs (queda guardado aunque cierres el juego).
// Esto NO es de red: cada jugador tiene sus propias monedas en su celular.
// En la partida el emoji se manda por nombre (PlayerEmojiHandler), y como todos
// tienen las imagenes en el juego, los demas lo ven aunque no lo hayan comprado.
public static class TiendaDatos
{
    // Un emoji de la tienda
    public struct Item
    {
        public string id;      // nombre del archivo: Resources/Emojis/emoji_[id].png
        public string nombre;  // el nombre que se ve en la tienda
        public int precio;     // si es 0 viene gratis con el juego
        public Item(string id, string nombre, int precio) { this.id = id; this.nombre = nombre; this.precio = precio; }
    }

    // Lista de todos los emojis de la tienda, en el orden en que aparecen en la gondola (5 por estante).
    // Para cambiar un precio o agregar un emoji se toca solo esta lista.
    // Los de OpenMoji estan nombrados en los creditos.
    public static readonly Item[] Catalogo =
    {
        new Item("enojo",    "Enojo",    50),
        new Item("llanto",   "Llanto",   50),
        new Item("dormido",  "Dormido",  50),
        new Item("amor",     "Amor",     75),
        new Item("dinero",   "Plata",    75),
        new Item("panda",    "Panda",   100),
        new Item("fideos",   "Fideos",  100),
        new Item("dragon",   "Dragon",  150),
        new Item("alerta",   "Alerta",    0),
        new Item("susto",    "Susto",     0),
        new Item("risa",     "Risa",      0),
        new Item("sospecha", "Sospecha",  0),
        new Item("sombrero", "Sombrero",  0),
    };

    // Los 5 emojis que tiene la rueda la primera vez que jugas
    public static readonly string[] RuedaInicial = { "alerta", "susto", "risa", "sospecha", "sombrero" };

    // Cuantas monedas se ganan
    public const int PremioPorPartida = 10;      // por jugar una partida
    public const int PremioPorGanar = 20;        // extra si gana tu bando
    public const int RegaloDeBienvenida = 100;   // la primera vez que abris el juego, para poder probar la tienda

    // Los nombres con los que se guarda cada cosa en PlayerPrefs
    private const string KMonedas = "tienda_monedas";
    private const string KComprados = "tienda_comprados";
    private const string KRueda = "tienda_rueda";
    private const string KBienvenida = "tienda_bienvenida";

    // Aviso para la pantalla: cada vez que cambian las monedas, las compras o la rueda,
    // se dispara esto y la tienda se vuelve a dibujar sola.
    public static event Action Cambio;

    // Las monedas que tenes
    public static int Monedas
    {
        get
        {
            // si es la primera vez, te damos el regalo de bienvenida
            if (PlayerPrefs.GetInt(KBienvenida, 0) == 0)
            {
                PlayerPrefs.SetInt(KBienvenida, 1);
                PlayerPrefs.SetInt(KMonedas, PlayerPrefs.GetInt(KMonedas, 0) + RegaloDeBienvenida);
                PlayerPrefs.Save();
            }
            return PlayerPrefs.GetInt(KMonedas, 0);
        }
        // nunca puede quedar en negativo
        private set { PlayerPrefs.SetInt(KMonedas, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Suma monedas y avisa a la pantalla
    public static void Sumar(int cantidad)
    {
        Monedas = Monedas + cantidad;
        Cambio?.Invoke();
    }

    // Al terminar la partida: 10 por jugar y 20 mas si gano tu bando.
    // La llama el GameManager cuando llega el aviso de fin de partida.
    public static void PremiarFinDePartida(bool gane)
    {
        Sumar(PremioPorPartida + (gane ? PremioPorGanar : 0));
    }

    // Busca un emoji en la lista por su nombre
    public static Item Buscar(string id)
    {
        foreach (Item it in Catalogo) if (it.id == id) return it;
        return new Item(id, id, 0);
    }

    // Lee la lista de emojis comprados (se guarda como texto: "panda,dragon,amor")
    private static List<string> Comprados()
    {
        return new List<string>(PlayerPrefs.GetString(KComprados, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
    }

    // Te dice si ese emoji es tuyo (porque es gratis o porque lo compraste)
    public static bool Tiene(string id)
    {
        return Buscar(id).precio == 0 || Comprados().Contains(id);
    }

    // Compra un emoji. Devuelve true si se compro (o si ya era tuyo)
    // y false si no te alcanzan las monedas.
    public static bool Comprar(string id)
    {
        if (Tiene(id)) return true;                 // ya lo tenes, no se cobra de nuevo
        Item it = Buscar(id);
        if (Monedas < it.precio) return false;      // no alcanza
        Monedas = Monedas - it.precio;              // se descuentan las monedas
        List<string> lista = Comprados();
        lista.Add(id);                              // se agrega a la lista de comprados
        PlayerPrefs.SetString(KComprados, string.Join(",", lista));
        PlayerPrefs.Save();
        Cambio?.Invoke();                           // avisa a la pantalla
        return true;
    }

    // Borra todo lo de la tienda y te vuelve a dar el regalo de bienvenida.
    // Es para probar en el editor (tecla F10 en TiendaUI).
    public static void Reiniciar()
    {
        PlayerPrefs.DeleteKey(KMonedas);
        PlayerPrefs.DeleteKey(KComprados);
        PlayerPrefs.DeleteKey(KRueda);
        PlayerPrefs.DeleteKey(KBienvenida);
        PlayerPrefs.Save();
        Cambio?.Invoke();
    }

    // Los 5 emojis de tu rueda, en orden (el primero va a la derecha y sigue girando hacia arriba).
    // Si lo guardado esta mal o falta algo, devuelve la rueda de siempre.
    public static string[] Rueda()
    {
        string[] partes = PlayerPrefs.GetString(KRueda, "").Split(',');
        if (partes.Length != RuedaInicial.Length) return (string[])RuedaInicial.Clone();
        foreach (string p in partes) if (!Tiene(p)) return (string[])RuedaInicial.Clone();
        return partes;
    }

    // Pone un emoji en un lugar de la rueda (lugar = 0 a 4).
    // Si ese emoji ya estaba en otro lugar, se intercambian.
    public static void PonerEnRueda(int lugar, string id)
    {
        if (!Tiene(id)) return;                     // solo se pueden poner emojis tuyos
        string[] r = Rueda();
        if (lugar < 0 || lugar >= r.Length) return;
        int yaEstaba = Array.IndexOf(r, id);        // se fija si ya estaba en la rueda
        if (yaEstaba >= 0) r[yaEstaba] = r[lugar];  // si estaba, el que se saca va a su lugar viejo
        r[lugar] = id;
        PlayerPrefs.SetString(KRueda, string.Join(",", r));
        PlayerPrefs.Save();
        Cambio?.Invoke();
    }
}
