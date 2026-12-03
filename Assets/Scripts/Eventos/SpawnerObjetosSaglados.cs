using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
public class SpawnerObjetosSaglados : NetworkBehaviour
{
    [Header("Configuración del Prefab y Spawns")]
    [SerializeField] private GameObject objetoSagladoPrefab;
    [SerializeField] private Transform[] puntosDeSpawnSaglados;
    [SerializeField] private int cantidadASpawnear = 5;

    [Header("Sprites de Objetos Sagrados")]
    [Tooltip("Elije los sprites de los Objetos Saglados")]
    [SerializeField] private Sprite[] spritesObjetosSaglados;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer) return;
        SpawnearObjetosSaglados();

    }

    private void SpawnearObjetosSaglados()
    {
        if (objetoSagladoPrefab == null || puntosDeSpawnSaglados == null || puntosDeSpawnSaglados.Length == 0)
        {
            Debug.LogError("[SpawnerObjetosSagrados] Faltan asignar el Prefab o los Puntos de Spawn en el Inspector.");
            return;
        }

        //CREO LISTA CON LOS INIDCES DISPONIBLES
        List<int> indicesPuntosDisponiblesSaglados = new List<int>();
        for (int i = 0; i < puntosDeSpawnSaglados.Length; i++)
        {
            if (puntosDeSpawnSaglados[i] != null) indicesPuntosDisponiblesSaglados.Add(i);
        }

        // Limita la cantidad según cuántos puntos reales hay disponibles
        int limite = Mathf.Min(cantidadASpawnear, indicesPuntosDisponiblesSaglados.Count);

        for (int i = 0; i < limite; i++)
        {
            int randIndex = Random.Range(0, indicesPuntosDisponiblesSaglados.Count);
            int puntoElegidoIndex = indicesPuntosDisponiblesSaglados[randIndex];
            indicesPuntosDisponiblesSaglados.RemoveAt(randIndex);

            Transform punto = puntosDeSpawnSaglados[puntoElegidoIndex];

            //Instanciar el Servidor
            GameObject nuevoObjeto = Instantiate(objetoSagladoPrefab, punto.position, punto.rotation);

            //Hacer el spawn en Netcode
            NetworkObject netObj = nuevoObjeto.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                netObj.Spawn();

                //Si hay sprites confirmados, le asignamos uno distinto a cada onjeto y lo remplicamos a todos cleintes
                if (spritesObjetosSaglados != null && spritesObjetosSaglados.Length > 0)
                {
                    int spriteIndex = i % spritesObjetosSaglados.Length; // Rotación de sprites
                    AplicarSpriteRpc(netObj, spriteIndex);
                }
            }
        }
    }

    // RPC que le indica a TODOS los jugadores (Host + Clientes) qué Sprite mostrarle a cada objeto
    [Rpc(SendTo.Everyone)]
    private void AplicarSpriteRpc(NetworkObjectReference netObjRef, int spriteIndex)
    {
        if (netObjRef.TryGet(out NetworkObject netObj))
        {
            SpriteRenderer sr = netObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && spriteIndex >= 0 && spriteIndex < spritesObjetosSaglados.Length)
            {
                sr.sprite = spritesObjetosSaglados[spriteIndex];
            }
        }
    }

}
