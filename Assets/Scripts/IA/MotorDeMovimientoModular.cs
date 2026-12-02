using System;
using UnityEngine;
using Unity.Netcode;

//Motor de movimiento modular y autoriativo del servidor.
public class MotorDeMovimientoModular : NetworkBehaviour
{

    [Header("Configuración de Movimiento")] //Le agrego un titulo dentro del inspector para tener más orden visual 
    [SerializeField] private float velocidad = 5f;// Asinga un valor por defecto y evita que sea alterado por otra clase o script ajeno
    [SerializeField] private float distanciaDetencion = 0.2f;// Solo pude ser ajustado por aca en el inspector o en este mismo script.


    [Header("Configuracion del sensor de NPC's")]
    [SerializeField] private float offSetOrigenSensor = 0.4f;
    [SerializeField] private float distanciaSensor = 1.5f; //Distancia para frenar antes de chocar
    [SerializeField] private LayerMask capaDelObjeto; //Capa donde esta configurado los profeab de los objetos colicionables


    //Este evento se emitirá en el servidor al llegar al punto determinado
    public event Action<Transform> OnLlegadaAlObjetivo;

    private Transform destinoActual;
    private bool enMovimiento = false;

    public bool EnMovimiento => enMovimiento;

    // Update is called once per frame
    void Update()
    {
        //Vector2 direccion = ((Vector2)destinoActual.position - (Vector2)transform.position).normalized;
        //Corroboramos que sea el servidor para que no sea ejecutado por cleintes
        if (!IsServer) return;
        
        if (!enMovimiento || destinoActual == null) return;

        //if (HayObstaculoEnfrente(direccion)) return;

            Mover();
    }

    //És la palanca de encendido, el manager llama a esta funcion, le asigna el punto de destino, el motor guarda el punto y activa la bandera con el true
    public void MoverHasta(Transform nuevoDestino)
    {
        if (!IsServer) return;
        if (nuevoDestino == null) return;

        destinoActual = nuevoDestino;
        enMovimiento = true;


    }

    //Logica de desplazamiento del objeto
    private void Mover()
    {
        //Calcula la direaccion hacia el destino
        Vector2 direccion = ((Vector2)destinoActual.position - (Vector2)transform.position).normalized;

        //Sensor de un objeto más adelante
        if (HayObstaculoEnfrente(direccion))
        {
            return; //Espera hasta que se despeje el camino
        }

        float distanciaRestante = Vector2.Distance(transform.position, destinoActual.position);

        if (distanciaRestante <= distanciaDetencion)
        {
            enMovimiento = false;

            Transform puntoAlcanzado = destinoActual;
            destinoActual = null;

            //Notifica al Manager del Objeto
            OnLlegadaAlObjetivo?.Invoke(puntoAlcanzado);
        }
        else
        {
            //El servidor mueve la posición fisica
            transform.position = Vector2.MoveTowards(
                transform.position,
                destinoActual.position,
                velocidad * Time.deltaTime
                );

        }

    }

    //Metodo privado del sensor, lanza un Raycast2D en direccion de marcha.
    private bool HayObstaculoEnfrente(Vector2 direccion)
    {
        Vector2 origenRaycast = (Vector2)transform.position + (direccion * offSetOrigenSensor); //Adelantamos el origen un poco para que el reayo nazca fuera de su propio gestor

        RaycastHit2D hit = Physics2D.Raycast(origenRaycast, direccion, distanciaSensor, capaDelObjeto);

        //Dibuja una linea roja si detecta algo o verde si nada
        Debug.DrawRay(origenRaycast, direccion * distanciaSensor, (hit.collider != null && hit.collider.transform.root != transform.root) ? Color.red : Color.green);

        //Si el rayo detecta algo en la capa y no es el propio objeto que lleva el script... 
        if (hit.collider != null && hit.collider.transform.root != transform.root)
        {
            return true; //Frena momentaneamente 
        }
        return false;//Camino libre
    }


}
