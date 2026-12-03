using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class RoundManager : NetworkBehaviour
{
    public static RoundManager Instance { get; private set; }

    public enum GameState
    {
        WaitingToStart,
        TaskPhase, // Tiempo para hacer tareas y robar
        DebatePhase, // Tiempo para debatir y votar
        RoundEnd, // Resolución de votación
        GameOver  // Fin de la partida
    }

    [Header("Configuración de Tiempos (Segundos)")]
    [SerializeField] private float taskPhaseDuration = 60f;
    [SerializeField] private float debatePhaseDuration = 30f;
    [SerializeField] private float roleCardDuration = 6.5f; // lo que dura la credencial de rol al empezar

    [Header("Variables de Red")]
    public NetworkVariable<GameState> currentGameState = new NetworkVariable<GameState>(
        GameState.WaitingToStart, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    public NetworkVariable<float> timeRemaining = new NetworkVariable<float>(
        0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    public NetworkVariable<int> currentRound = new NetworkVariable<int>(
        1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    public NetworkVariable<int> totalRounds = new NetworkVariable<int>(
        1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (IsServer)
        {
            StartCoroutine(GameLoopRoutine());
        }
    }

    private IEnumerator GameLoopRoutine()
    {
        float timeout = 10f;
        while (NetworkManager.Singleton.ConnectedClients.Count < LobbyConnection.JugadoresEsperados && timeout > 0f)
        {
            yield return new WaitForSeconds(0.2f);
            timeout -= 0.2f;
        }

        yield return new WaitForSeconds(1f); // Breve margen para que spawneen los PlayerObjects

        //  Ahora sí: ya están todos conectados. Calculamos N - 1 rondas y repartimos roles
        int totalPlayers = NetworkManager.Singleton.ConnectedClients.Count;
        totalRounds.Value = Mathf.Max(1, totalPlayers - 1);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AssignRolesToPlayers();
        }
        // (Opcional) Si tenés VotingManager, también refrescamos la lista de vivos acá:
        if (VotingManager.Instance != null)
        {
            VotingManager.Instance.alivePlayers.Clear();
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                VotingManager.Instance.alivePlayers.Add(clientId);
            }
        }

        // Pantalla de rol (credencial): todos ven quien son con los controles quietos y el reloj parado
        currentGameState.Value = GameState.WaitingToStart;
        SetPlayerControlsRpc(false);
        yield return new WaitForSeconds(6f);
        ShowRoleCardRpc();
        yield return new WaitForSeconds(roleCardDuration);
        currentGameState.Value = GameState.WaitingToStart;
        yield return new WaitForSeconds(1f);

        while (currentRound.Value <= totalRounds.Value)
        {
            // FASE DE TAREAS / ROBO
            currentGameState.Value = GameState.TaskPhase;
            timeRemaining.Value = taskPhaseDuration;
            SetPlayerControlsRpc(true);
            while (timeRemaining.Value > 0)
            {
                yield return new WaitForSeconds(1f);
                timeRemaining.Value -= 1f;

                // Si el Ladrón robó todo o terminó la partida, salimos del bucle
                if (GameManager.Instance != null && GameManager.Instance.isGameOver.Value)
                {
                    yield break;
                }
            }
            // FASE DE DEBATE Y VOTACIÓN 
            currentGameState.Value = GameState.DebatePhase;
            timeRemaining.Value = debatePhaseDuration;
            SetPlayerControlsRpc(false); // Congelamos controles

            if (VotingManager.Instance != null) VotingManager.Instance.StartVotingSession();

            while (timeRemaining.Value > 0)
            {
                yield return new WaitForSeconds(1f);
                timeRemaining.Value -= 1f;
            }
            // RESOLUCIÓN DE LA RONDA
            currentGameState.Value = GameState.RoundEnd;
            if (VotingManager.Instance != null) VotingManager.Instance.ResolveVotes();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CheckWinConditions();
                if (GameManager.Instance.isGameOver.Value)
                {
                    yield break;
                }
            }
            if (currentRound.Value >= totalRounds.Value) break; // era la ultima ronda: no pasamos a "3/2"
            currentRound.Value++;
            yield return new WaitForSeconds(3f);
        }

        // FIN DE LA PARTIDA
        currentGameState.Value = GameState.GameOver;
        // Si se terminaron las rondas y nadie atrapo al ladron, el ladron se escapa y gana
        if (GameManager.Instance != null) GameManager.Instance.FinPorRondas();
        Debug.Log("<color=orange>[ROUND MANAGER] Se completaron todas las rondas.</color>");
    }

    [Rpc(SendTo.Everyone)]
    private void ShowRoleCardRpc()
    {
        if (RolIdentidadUI.Instance != null) RolIdentidadUI.Instance.MostrarMiIdentidadAhora();
    }

    [Rpc(SendTo.Everyone)]
    private void SetPlayerControlsRpc(bool canMove)
    {
        if (NetworkManager.Singleton.LocalClient != null &&
            NetworkManager.Singleton.LocalClient.PlayerObject != null)
        {
            var playerController = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.SetState(canMove ? PlayerController.PlayerState.Idle : PlayerController.PlayerState.Frozen);
            }
        }
    }

}
