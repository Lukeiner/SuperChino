using UnityEngine;
using Unity.Netcode;
using System.Linq;


public class ManagerCliente : NetworkBehaviour
{
    [Header("Referencias Modulares")]
    [SerializeField] private MotorDeMovimientoModular motor;

    [Header("Tags de rutas")]
    [SerializeField] private string tagCaja = "Caja1"; //Tag de las cajas es Caja1
    [SerializeField] private string tagSalida = "Salida1"; //Tag de las salidas es Salida1

    //private int indicePuntoAcutal = 0;
    private bool esperandoAtencion = false;
    private SpawnerModular spawnerOrigen; 
    private Transform puntosSpawnAsignado;

    //Propiedad publica para que otros componentes sepan si el cliente esta listo para ser atendido
    public bool EsperandoAtencion => esperandoAtencion;

    //Metodo publico inizializador
    public void Inicializar(SpawnerModular spawner, Transform punto) 
    { 
        spawnerOrigen = spawner; 
        puntosSpawnAsignado = punto; 
    }

    public override void OnNetworkSpawn() //Esta señal despierta al Cliente cuando el Spawner modualr raliza el parto del cliente en Red
    {
        base.OnNetworkSpawn();

        if (!IsServer) return;

        if (motor != null)
        {
            //Suscribe a la señal del motor cuando llegue a un punto
            motor.OnLlegadaAlObjetivo += AlLlegarAlObjetivo;
            IrALaCajaMasCercana();
        }
    }
    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        if (IsServer && motor != null)
        {
            motor.OnLlegadaAlObjetivo -= AlLlegarAlObjetivo;
        }
    }

    private void Awake()
    {

        if (motor == null)
            motor = GetComponentInChildren<MotorDeMovimientoModular>();


    }

    private void IrALaCajaMasCercana()
    {
        Transform cajaCercana = ObtenerPuntoMasCercanoPorTag(tagCaja);

        if (cajaCercana != null)
        {
            
            if (motor != null)
            {
                motor.MoverHasta(cajaCercana);
            }
            if (spawnerOrigen != null && puntosSpawnAsignado != null)
            {
                spawnerOrigen.LiberarPunto(puntosSpawnAsignado);
                puntosSpawnAsignado = null;
            }

            
            
        }
        else
        {
            Debug.LogWarning($"[ManagerCliente] No se encontró ninguna caja con el Tag '{tagCaja}'.");
        }


    }
    //Evento al llegar al objetivo actual
    private void AlLlegarAlObjetivo(Transform puntoAlcanzado)
    {
        if (!IsServer) return;


        if (puntoAlcanzado.CompareTag(tagSalida))
        {
            Debug.Log("[ManagerCliente] Llegó a la salida. Despawneando de la red...");
            if (NetworkObject != null && NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn();
            }
        }
        else if (puntoAlcanzado.CompareTag(tagCaja))
        {
            esperandoAtencion = true;
            Debug.Log($"[ManagerCliente] Llegó a {puntoAlcanzado.name}. Esperando ser atnedid@...");
        }
    }

    //Este sería el metodo para enviar la señal de que el cliente fue atendido
    public void ClienteAtendido()
    {
        if (!IsServer || !esperandoAtencion) return;

        esperandoAtencion = false;
        Debug.Log("[ManagerCliente] ¡Cliente atendido! Avanza al siguiente punto...");

        Transform salidaCercana = ObtenerPuntoMasCercanoPorTag(tagSalida);
        if (salidaCercana != null)
        {
            motor.MoverHasta(salidaCercana);
        }
        else
        {
            Debug.LogWarning($"[ManagerCliente] No se encontró ninguna salida con el Tag '{tagSalida}'.");
        }
    }

    //Funcion de prevencion para buscar el objeto más cercano al Tag
    private Transform ObtenerPuntoMasCercanoPorTag(string tagBuscado)
    {
        GameObject[] objetosConTag = GameObject.FindGameObjectsWithTag(tagBuscado);
        if (objetosConTag.Length == 0) return null;

        return objetosConTag
            .Select(go => go.transform) 
            .OrderBy(t => Vector2.Distance(transform.position, t.position)) 
            .FirstOrDefault();

    }

}