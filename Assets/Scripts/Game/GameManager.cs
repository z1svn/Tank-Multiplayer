using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
   
    /// It lives on a single networked object in the scene and
    /// runs the SERVER-AUTHORITATIVE parts of the game: spawning each player's tank,
    /// assigning colors, tracking how many tanks are alive, and deciding the winner.
    public class GameManager : NetworkBehaviour
    {
    
        public static GameManager Instance { get; private set; }

        public static event System.Action<bool> OnMatchOver;

        [Header("Spawning")]
        [SerializeField] private GameObject playerTankPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private TankPalette palette;

        public NetworkVariable<int> AliveCount =
            new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly Dictionary<ulong, NetworkObject> _aliveTanks = new Dictionary<ulong, NetworkObject>();

        public NetworkVariable<bool> MatchStarted =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this)
                Instance = null;
        }

        [Rpc(SendTo.Server)]
        public void RequestStartMatchRpc()
        {
            // server only from here 
            if (MatchStarted.Value)
                return;
            MatchStarted.Value = true;

            int i = 0;
            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
            {
                SpawnTankForClient(clientId, i);
                i++;
            }

            AliveCount.Value = _aliveTanks.Count;
        }


        private void SpawnTankForClient(ulong clientId, int index)
        {
            if (playerTankPrefab == null || spawnPoints == null || spawnPoints.Length == 0)
                return;

            Transform spawn = spawnPoints[index % spawnPoints.Length];
            GameObject tank = Instantiate(playerTankPrefab, spawn.position, spawn.rotation);

            NetworkObject netObj = tank.GetComponent<NetworkObject>();

            netObj.SpawnWithOwnership(clientId);

            TankColor color = tank.GetComponent<TankColor>();
            if (color != null)
                color.ColorIndex.Value = index;

            _aliveTanks[clientId] = netObj;
        }


        public void OnTankEliminated(ulong clientId)
        {
            if (!IsServer)
                return;

            _aliveTanks.Remove(clientId);
            AliveCount.Value = _aliveTanks.Count;

            if (_aliveTanks.Count <= 1)
            {
                ulong winnerId = ulong.MaxValue;
                foreach (var kvp in _aliveTanks)
                {
                    winnerId = kvp.Key;
                    break;
                }

                AnnounceWinnerRpc(winnerId);
            }
        }

        [Rpc(SendTo.Everyone)]
        private void AnnounceWinnerRpc(ulong winnerClientId)
        {
            bool localPlayerWon = NetworkManager.Singleton.LocalClientId == winnerClientId;
            OnMatchOver?.Invoke(localPlayerWon);
        }
    }
}
