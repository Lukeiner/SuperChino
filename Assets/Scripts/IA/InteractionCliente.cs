using UnityEngine;
using Unity.Netcode;


public class InteractionCliente : BaseInteractable
{
    [Header("Referencias Modulares")]
    [SerializeField] private ManagerCliente managerCliente;

    [Header("Configuracion de Interacción")]
    [SerializeField] private float tiempoDeAtencion = 4f;

    private RoleType rolRequerido = RoleType.Cajero;

    public float TiempoDeAtencion => tiempoDeAtencion;

    private void Awake()
    {
        //En caso de que no se alla asignado en el inspector manueltmente, lo busca en el mismo GameObject
        if (managerCliente == null)
            managerCliente = GetComponent<ManagerCliente>();

        despawnOnComplete = false; //Evitamos que el BaseInteractable destruya el Cliente
    }

    //Consulta si el jugador puede interactuar en este momento
    public override bool CanPlayerInteract(PlayerIdentity playerIdentity)
    {
        //En caso de que no haya manager o la tarea fue completada, no se pude atender a este
        if (isCompleted.Value || managerCliente == null) return false;
        //Esto hace que solo interactue con el Cliente si este llego a la caja y espera
        if (!managerCliente.EsperandoAtencion) return false;

        if (playerIdentity != null && playerIdentity.CurrentRole != rolRequerido) //Valida el rol, si es correcto, no se detiene la lógica :)
        {
            return false;
        }

        return true;
    }

    //Se ejecuta en el servidor al completarse la tarea
    protected override void OnInteractionCompletedServer(PlayerIdentity playerIdentity)
    {
        base.OnInteractionCompletedServer(playerIdentity);

        Debug.Log($"[InteraccionCliente] Servidor: Cliente atendido por {playerIdentity.name}");
    
        //Avisamos al ManagerCliente que continue con la ruta de salida
        if (managerCliente != null)
        {
            managerCliente.ClienteAtendido();
        }
    }

}
