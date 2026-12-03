using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

public class SpawnerItems : NetworkBehaviour
{
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private Transform[] puntosDeItemsSpawn;
    [SerializeField] private int cantidadDeItemsAlIniciar;
    [SerializeField] private int limiteMaxDeItemsEnEscena;
    [SerializeField] private float tiempoDeEsperaDeSpawnDeItems;
    private List<Transform> puntosDeItemsLibres; 
    private int cantidadDeItemsSpawneadosActualmente; 

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer) return;


        puntosDeItemsLibres = new List<Transform>(puntosDeItemsSpawn);


        for (int i = 0; i < cantidadDeItemsAlIniciar; i++) 
        {
            SpawnearItems();
        }

        StartCoroutine(RutinaDeSpawnItems());

    }

    private void SpawnearItems()
    {

        if (puntosDeItemsLibres.Count == 0) return;
        if (cantidadDeItemsSpawneadosActualmente >= limiteMaxDeItemsEnEscena) return;

        int indiceAleatorioDeSpawnItem = Random.Range(0, puntosDeItemsLibres.Count);
        Transform puntoItemElegido = puntosDeItemsLibres[indiceAleatorioDeSpawnItem];

        GameObject nuevoItem = Instantiate(itemPrefab, puntoItemElegido.position, puntoItemElegido.rotation);
        nuevoItem.GetComponent<NetworkObject>().Spawn();


        BaseInteractable item = nuevoItem.GetComponentInChildren<BaseInteractable>();
        if (item != null)
        {
            item.Inicializar(this, puntoItemElegido);
        }
        else
        {
            Debug.LogError($"[SPAWNER DE ITEMS] El Prefab {nuevoItem.name} no tiene el script ObjectInteraction!");
        }

        puntosDeItemsLibres.RemoveAt(indiceAleatorioDeSpawnItem); 
        cantidadDeItemsSpawneadosActualmente++;
    }

    private IEnumerator RutinaDeSpawnItems()
    {
        while (true)
        {
            yield return new WaitForSeconds(tiempoDeEsperaDeSpawnDeItems);

            SpawnearItems();

        }
    }

    public void LiberarPuntoItem(Transform puntoItemADevolver)
    {

        if (!IsServer) return;

        puntosDeItemsLibres.Add(puntoItemADevolver);
        cantidadDeItemsSpawneadosActualmente--;
        

        

    }
}