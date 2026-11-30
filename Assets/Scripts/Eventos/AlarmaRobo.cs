using UnityEngine;
using Unity.Netcode;
using System.Collections;
public class AlarmaRobo : NetworkBehaviour
{
    public static AlarmaRobo Instance;
    [SerializeField] private float duracion = 3f;

    private bool mostrando = false;
    private string texto = "";

    private void Awake()
    {
        Instance = this;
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
        StartCoroutine(MostrarAlarma());
    }    

    private IEnumerator MostrarAlarma()
    {
        texto = SoyLadron() ? "Te escucharon" : "Robaron algo";
        mostrando = true;
        yield return new WaitForSeconds(duracion);
        mostrando = false;
    }    

    private bool SoyLadron()
    {
        var jugador = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (jugador == null) return false;
        var identidad = jugador.GetComponent<PlayerIdentity>();
        return identidad != null && identidad.IsLadron();
    }

    //Esto es lo que dibuja en pantalla.
    private void OnGUI()
    {
        if (!mostrando) return;
        GUI.color = new Color(1f, 0f, 0f, 0.4f); //color rojo.
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);

        //texto blanco, en negrita y centrado.
        GUI.color = Color.white;
        GUIStyle estilo = new GUIStyle(GUI.skin.label);
        estilo.fontSize = Screen.height / 10;
        estilo.fontStyle = FontStyle.Bold;
        estilo.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), texto, estilo);
    }
    
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F11)) StartCoroutine(MostrarAlarma()); // para probar si funciona
    }
}
