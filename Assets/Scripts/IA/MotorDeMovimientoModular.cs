using System;
using UnityEngine;
using Unity.Netcode;

//Motor de movimiento modular y autoriativo del servidor.
public class MotorDeMovimientoModular : NetworkBehaviour
{

    [Header("Configuración de Movimiento")] //Le agrego un titulo dentro del inspector para tener más orden visual 
    [SerializeField] private float velocidad = 5f;// Asinga un valor por defecto y evita que sea alterado por otra clase o script ajeno
    [SerializeField] private float distanciaDetencion = 0.1f;// Solo pude ser ajustado por aca en el inspector o en este mismo script.

    //Este evento se emitirá en el servidor al llegar al punto determinado
    public event Action<Transform> OnLlegadaAlObjetivo;

    private Transform destinoActual;
    private bool enMovimiento = false;

    public bool EnMovimiento => enMovimiento;

    // Update is called once per frame
    void Update()
    {
        //Corroboramos que sea el servidor para que no sea ejecutado por cleintes
        if (!IsServer) return;
        
        if (!enMovimiento || destinoActual == null) return;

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

}
