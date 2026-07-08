using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace TankRemake
{

    /// Handles getting players connected using the Unity "Multiplayer Sessions" API


    public class RelayConnection : MonoBehaviour
    {
        [Tooltip("Maximum players allowed in a session (host + clients).")]
        public int maxPlayers = 3;


        public string JoinCode { get; private set; }

        public ISession CurrentSession { get; private set; }

        public event System.Action<string> OnStatus;

        public bool IsHost =>
            Unity.Netcode.NetworkManager.Singleton != null && Unity.Netcode.NetworkManager.Singleton.IsHost;

        private async System.Threading.Tasks.Task EnsureSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public async System.Threading.Tasks.Task LeaveGameAsync()
        {
            if (CurrentSession != null)
            {
                try
                {
                    OnStatus?.Invoke("Leaving session...");
                    await CurrentSession.LeaveAsync();
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[RelayConnection] Error leaving session: " + e.Message);
                }
                finally
                {
                    CurrentSession = null;
                    JoinCode = null;
                }
            }
            else
            {
                if (Unity.Netcode.NetworkManager.Singleton != null)
                {
                    Unity.Netcode.NetworkManager.Singleton.Shutdown();
                }
            }
        }

        /// Create a new game. This becomes the HOST. On success the join code is reported via OnStatus so the UI can display it.
        public async void CreateGame()
        {
            try
            {
                OnStatus?.Invoke("Creating game...");
                await EnsureSignedInAsync();

                var options = new SessionOptions { MaxPlayers = maxPlayers }.WithRelayNetwork();

                CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                JoinCode = CurrentSession.Code;

                OnStatus?.Invoke(JoinCode);
            }
            catch (System.Exception e)
            {
                OnStatus?.Invoke("Error: " + e.Message);
            }
        }

        /// Join an existing game by its code. This becomes a CLIENT. The Sessions
        public async void JoinGame(string code)
        {
            try
            {
                OnStatus?.Invoke("Joining game...");
                await EnsureSignedInAsync();

                CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                JoinCode = CurrentSession.Code;

                OnStatus?.Invoke("Joined!");
            }
            catch (System.Exception e)
            {
                OnStatus?.Invoke("Error: " + e.Message);
            }
        }
    }
}
