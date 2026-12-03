using UnityEngine;
using Unity.Netcode;

public class ManagerCliente : NetworkBehaviour
{
    [Header("Referencias Modulares")]
    [SerializeField] private MotorDeMovimientoModular motor;

    [Header("Configuración del Recorrido")]
    [SerializeField] private Transform[] puntosRuta; //Aqui pongo lois puntos de la ruta de mi Cliente o mejor concoida como Karen la clietna frecuenta
    // [0] = PuntoCaja, [1] = PuntoSalida

    private int indicePuntoAcutal = 0;
    private bool esperandoAtencion = false;


    private SpawnerModular spawnerOrigen; 
    private Transform puntosSpawnAsignado;

    //Propiedad publica para que otros componentes sepan si el cliente esta listo para ser atendido
    public bool EsperandoAtencion => esperandoAtencion;

    // Copia la ruta de otro cliente (el de la escena). La usa SpawnerModular antes de hacer Spawn().
    public void CopiarRutaDe(ManagerCliente otro)
    {
        if (otro != null && otro.puntosRuta != null) puntosRuta = (Transform[])otro.puntosRuta.Clone();
    }

    //Metodo publico inizializador
    public void Inicializar(SpawnerModular spawner, Transform punto) 
    { 
        spawnerOrigen = spawner; puntosSpawnAsignado = punto; 
    }

    public override void OnNetworkSpawn() //Esta señal despierta al Cliente cuando el Spawner modualr raliza el parto del cliente en Red
    {
        if (!IsServer) return;

        if (motor != null)
        {
            //Suscribe a la señal del motor cuando llegue a un punto
            motor.OnLlegadaAlObjetivo += AlLlegarAlPunto;

            //Ordeno iniciar la marcha hacia el primer punto
            IniciarMovimientoAlSiguientePunto();
        }
    }


    public override void OnNetworkDespawn()
    {
        if (IsServer && motor != null)
        {
            motor.OnLlegadaAlObjetivo -= AlLlegarAlPunto;
        }
    }

    private void AlLlegarAlPunto(Transform puntoAlcanzado)
    {
        if (!IsServer) return;

        //Lógica de Despawn al llegar al ultimo punto del caino, osea, la salida del super
        if (indicePuntoAcutal >= puntosRuta.Length - 1)
        {
            Debug.Log($"[ManagerCliente] Se ha retirado content@ por su compra en el SuperChino. Despawneo de la red...");
            if (NetworkObject != null && NetworkObject.IsSpawned)
            {
                NetworkObject.Despawn(); //Se ha ido del Super 
            }
            return;
            

        }
        //Al llegar a la caja y no tratarce de la salida, se detiene y quedaría en espera
        esperandoAtencion = true;
        Debug.Log($"[ManagerCliente] Llegó a {puntoAlcanzado.name}. Esperando atencion...");
    }

    //Este sería el metodo para enviar la señal de que el cliente fue atendido
    public void ClienteAtendido()
    {
        if (!IsServer) return;

        //Solo continua el paso si realmetne estaba esperando atencion
        if (esperandoAtencion)
        {
            esperandoAtencion = false;
            Debug.Log("[ManagerCliente] ¡Cliente atendido! Avanza al siguiente punto...");

            //Calcula el siguiente indice de ruta
            indicePuntoAcutal = (indicePuntoAcutal + 1) % puntosRuta.Length;
            IniciarMovimientoAlSiguientePunto();


        }
    }

    private void IniciarMovimientoAlSiguientePunto()
    {
        if (puntosRuta != null &&
            puntosRuta.Length > 0 &&
            indicePuntoAcutal < puntosRuta.Length &&
            puntosRuta[indicePuntoAcutal] != null)
        {
            motor.MoverHasta(puntosRuta[indicePuntoAcutal]); //Avanza hacia caja

            //Liberacion del punto de spawn
            if (indicePuntoAcutal == 0 && spawnerOrigen != null && puntosSpawnAsignado != null)
            {
                spawnerOrigen.LiberarPunto(puntosSpawnAsignado);
                puntosSpawnAsignado = null; //Limpia para asegurar de no liberarlo dos veces
            }

        }



    }

}