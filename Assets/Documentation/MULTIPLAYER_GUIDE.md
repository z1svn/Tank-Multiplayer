# The Ultimate Guide to Unity Multiplayer: Core Concepts & Manual Implementation Blueprint

This comprehensive guide is designed to take you from a basic understanding of local client-server networking to building a fully-featured, internet-playable, multiplayer tank combat game in **Unity 6** using **Netcode for GameObjects (NGO)** and **Unity Cloud Services**.

---

## Part 1: The Multiplayer Landscape & Core Concepts

### 1. The Internet Barrier: LAN vs. The Real World
When you build a multiplayer game on your local computer, connecting is simple: you run two copies of the game, one acts as the **Host** (Server + Client) on `localhost` (IP `127.0.0.1`), and the other connects directly to it as a **Client**. If you are on the same home network (LAN), you can type in your computer's internal IP address (like `192.168.1.15`) and play together.

However, when trying to play with a friend across the city over the internet, this direct connection fails. Here is why:
* **Firewalls & NATs:** Home internet routers act as protective shields. They block unauthorized incoming traffic. Your friend’s router does not know which device inside your home to send the game data to.
* **Public vs. Private IPs:** Your computer's IP (`192.168.x.x`) is private to your house. Your house has a single public IP address assigned by your Internet Service Provider (ISP).
* **The Traditional Solution:** Players had to go into their router settings and set up **Port Forwarding**, telling the router: *"Any traffic arriving on port 7777 must go directly to my gaming computer."* This is technically difficult and unsafe for average players.

---

### 2. The Cloud Rescue Team: Relay, Lobby, and Sessions

To bypass port forwarding and make connecting seamless, Unity provides cloud-hosted multiplayer services.

```
[Host / Player 1] <---> [ Unity Relay Server (Cloud) ] <---> [Client / Player 2]
         ^                                                      ^
         |-- (Creates Session)             (Joins via Code) ----|
```

#### A. Unity Relay
A **Relay Server** is a cloud-hosted middleman. 
1. The **Host** connects to the Relay server. The Relay server opens a secure, public port for that game instance and gives the Host a unique **Join Code** (e.g., `A7B9C`).
2. The **Client** connects to the Relay server and provides the Join Code.
3. Instead of connecting directly to each other, both players send their game packets to the Relay server, which forwards (relays) them. No port forwarding is required, and both players stay safe behind their firewalls.

#### B. Unity Lobby
A **Lobby** is a virtual waiting room that exists *before* the game starts. Players can browse a list of active lobbies, join one, chat, select colors, and wait for the Host to start the match.

#### C. Unity Multiplayer Sessions API
This is a modern Unity 6 API that acts as a single, high-level interface. Instead of manually configuring Relay, Lobby, and transport scripts, you tell the **Sessions API**: *"Create a session with 3 players using a Relay-backed network."* 
The API automatically:
1. Contacts Unity Services.
2. Allocates a Relay server.
3. Retrieves the Join Code.
4. Tells your `NetworkManager` to start acting as the Host.
5. Handles all connection details behind a single line of code.

---

### 3. Server Authority vs. Owner Authority

In any networked game, you must decide who has the "right" to change the state of game objects. If every player can change everything, the game state will desynchronize, and players can easily hack the game.

```
       [ Client 1 ]                    [ Server ]                    [ Client 2 ]
            |                              |                              |
    1. Input: "W key"                      |                              |
    2. Moves locally                       |                              |
    3. NetworkTransform -----------------> | (Updates position)           |
            |                              | ---------------------------> | (Smoothes position)
            |                              |                              |
    4. Clicks: "Fire"                      |                              |
    5. Sends Fire Rpc() -----------------> | (Validates cooldown)         |
            |                              | 6. Spawns Bullet             |
            |                              | 7. Bullet NetworkObject ---->| (Spawns bullet locally)
```

#### A. Owner Authority (Best for Movement)
* **What it means:** The player who physically owns the object calculates its state and broadcasts it to everyone else.
* **Why we use it for Tank Movement:** If the server had to validate every single pixel of movement before you moved, you would experience **input lag** (latency). Your tank would feel sluggish and unresponsive. By using Owner Authority, your tank moves instantly on your screen, and a `NetworkTransform` component automatically syncs your position to all other players.

#### B. Server Authority (Best for Combat, Health, & Rules)
* **What it means:** Only the Server can spawn objects, deal damage, modify health, or decide who wins. Clients can only make "requests" to the server.
* **Why we use it for Shooting & Health:** If clients had authority over damage, a modified client could instantly tell the server: *"I hit player 2 and dealt 9999 damage."* 
  * Under **Server Authority**, when you click the mouse, your tank script sends a request (**RPC**) to the server: *"I am at Position X and aiming in Direction Y, may I fire?"*
  * The server checks if you are alive, confirms your weapon cooldown, spawns the bullet, and replicates it to all screens.
  * When the bullet collides with another tank, the collision trigger runs **only on the server**. The server subtracts health from the hit tank and updates a synced variable (`NetworkVariable`). The clients simply read this variable to update their health bars.

---

## Part 2: Step-by-Step Manual Implementation Guide

This blueprint assumes you have a new Unity 6 project, the **Netcode for GameObjects** package installed, and two 3D models: `player_tank.fbx` and `projectiles.fbx`.

---

### Step 1: Setting up Input (New Input System)

We need to capture player keyboard/gamepad inputs using Unity's Event-Driven Input System.

1. In your Project window, right-click and select **Create > Input Actions**. Name it `TankControls`.
2. Double-click the file to open the Input Actions editor window.
3. Create an **Action Map** named `Gameplay`.
4. Inside `Gameplay`, add three actions:
   * **Move:** Set *Action Type* to **Value** and *Control Type* to **Vector2**.
     * Add a **Up\Down\Left\Right Composite** binding (WASD).
     * Add a **Gamepad > Left Stick** binding.
   * **Aim:** Set *Action Type* to **Value** and *Control Type* to **Vector2**.
     * Add a **Pointer > Position** binding (this captures mouse screen coordinates).
   * **Fire:** Set *Action Type* to **Button**.
     * Add a **Mouse > Left Button** binding.
     * Add a **Gamepad > Right Trigger** binding.
5. Click **Save Asset** at the top of the window.

---

### Step 2: Building the Bullet Prefab

The bullet is a server-authoritative moving object that explodes upon hitting a tank or solid obstacle.

```
[Bullet GameObject (Root)]  <-- NetworkObject, NetworkTransform, SphereCollider, Rigidbody, Bullet.cs
   └── [bullet01 (Mesh Child)] <-- MeshRenderer (with me_DefaultBullet material)
```

1. Drag `projectiles.fbx` into your scene, right-click it, select **Prefab > Unpack Completely**, and locate the child named `bullet01`.
2. Create a new empty GameObject in the scene hierarchy and name it `Bullet`.
3. Drag the `bullet01` mesh object to make it a child of your empty `Bullet` root. Reset its local position to `(0, 0, 0)`. Give it a visual scale of `(1.5, 1.5, 1.5)` so it reads clearly.
4. Select the `Bullet` root object and add the following components:
   * **Rigidbody:** Set *Is Kinematic* to **True** and disable *Use Gravity*.
   * **Sphere Collider:** Set *Is Trigger* to **True** and adjust the radius to `0.35`.
   * **NetworkObject:** (NGO core component required to spawn objects over the network).
   * **NetworkTransform:** (NGO component that automatically replicates the bullet's position from the server to clients).
5. Attach the **Bullet** script (see script implementations below) to the root object.
6. Drag your scene's `Bullet` object into a project folder named `Prefabs` to save it as an asset, then delete it from your scene hierarchy.

---

### Step 3: Building the Player Tank Prefab

The tank is composed of two independent moving sections: the **Body** (drives and rotates toward movement) and the **Turret** (rotates toward the pointer to aim).

```
[PlayerTank (Root)] <-- CharacterController, NetworkObject, NetworkTransform (Owner), Scripts
   ├── [Body (Child)] <-- Hull & Treads meshes
   └── [Turret (Child)] <-- Turret & Barrel meshes
          └── [FirePoint (Child)] <-- Empty transform at the tip of the barrel muzzle
```

1. Drag `player_tank.fbx` into your scene, right-click, select **Prefab > Unpack Completely**, and structure its child components as follows:
   * Create an empty GameObject named `PlayerTank` at `(0, 0, 0)`.
   * Create a child GameObject named `Body`. Parent the model's `hull02` and `treads` meshes to it.
   * Create a child GameObject named `Turret`. Parent the model's `turret01` and `barrel_default` meshes to it.
   * Create an empty child GameObject under `Turret` and name it `FirePoint`. Position it precisely at the physical tip of the barrel muzzle.
2. Select the `PlayerTank` root object and add the following components:
   * **Character Controller:** Set *Center* to `(0, 0.6, 0)`, *Radius* to `0.8`, and *Height* to `1.2`.
   * **NetworkObject**
   * **NetworkTransform:** In the Inspector, set **Authority Mode** to **Owner**. This tells the network that the client who spawns this tank is allowed to drive it, and the network should replicate their transform to others.
3. Attach the player scripts to the `PlayerTank` root:
   * `TankInput`
   * `TankMovement`
   * `TankAiming`
   * `TankShooter`
   * `TankHealth`
   * `TankColor`
   * `TankDust`
   * `LocalPlayerSetup`
4. Wire up the references in the Inspector on the `PlayerTank` root:
   * **TankInput:** Assign your `TankControls` Input Action asset.
   * **TankMovement:** Drag the `Body` child object into the *Hull* field.
   * **TankAiming:** Drag the `Turret` child object into the *Turret* field.
   * **TankShooter:** Drag your `Bullet` prefab into the *Bullet Prefab* field, and the `FirePoint` child object into the *Fire Point* field.
   * **TankHealth:** Add two elements to the *Visuals To Hide* list: drag the `Body` child and the `Turret` child into this array. (This hides the tank graphics when it dies while waiting for despawn).
   * **TankColor:** Drag the `hull02`, `turret01`, and `barrel_default` renderers into the *Colored Renderers* array.
5. Save this `PlayerTank` as a prefab in your `Prefabs` folder, then delete the instance from your scene.

---

### Step 4: The Core Script Implementations

Create these C# scripts inside your project. They are designed to compile cleanly and handle all replication natively.

#### 1. TankInput.cs
Reads raw player input using Unity's modern Event-Driven Input System.

```csharp
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankRemake
{
    public class TankInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset controls;

        private InputActionMap _gameplayMap;
        private InputAction _moveAction;
        private InputAction _aimAction;
        private InputAction _fireAction;

        private void Awake()
        {
            if (controls == null) return;

            _gameplayMap = controls.FindActionMap("Gameplay", throwIfNotFound: false);
            if (_gameplayMap == null) return;

            _moveAction = _gameplayMap.FindAction("Move", throwIfNotFound: false);
            _aimAction = _gameplayMap.FindAction("Aim", throwIfNotFound: false);
            _fireAction = _gameplayMap.FindAction("Fire", throwIfNotFound: false);
        }

        private void OnEnable() => _gameplayMap?.Enable();
        private void OnDisable() => _gameplayMap?.Disable();

        public Vector2 MoveAxis => _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        public bool FireHeld => _fireAction != null && _fireAction.IsPressed();

        public bool TryGetAimPoint(Camera cam, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;
            if (cam == null || _aimAction == null) return false;

            Vector2 screenPos = _aimAction.ReadValue<Vector2>();
            Ray ray = cam.ScreenPointToRay(screenPos);
            Plane ground = new Plane(Vector3.up, Vector3.zero);

            if (ground.Raycast(ray, out float distance))
            {
                worldPoint = ray.GetPoint(distance);
                return true;
            }
            return false;
        }
    }
}
```

#### 2. TankMovement.cs
Translates user inputs into physical CharacterController movements. Runs locally on the owning client.

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    [RequireComponent(typeof(CharacterController))]
    public class TankMovement : NetworkBehaviour
    {
        [SerializeField] private float maxSpeed = 13f;
        [SerializeField] private float acceleration = 100f;
        [SerializeField] private float braking = 7f;
        [SerializeField] private float rotationSpeed = 15f;
        [SerializeField] private float gravity = -80f;
        [SerializeField] private Transform hull;

        private CharacterController _controller;
        private TankInput _input;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<TankInput>();
            if (hull == null) hull = transform;
        }

        private void Update()
        {
            if (!IsOwner) return;

            float dt = Time.deltaTime;
            Vector2 move = _input != null ? _input.MoveAxis : Vector2.zero;
            Vector3 desired = new Vector3(move.x, 0f, move.y);
            
            if (desired.sqrMagnitude > 1f) desired.Normalize();
            desired *= maxSpeed;

            float rate = (desired.sqrMagnitude > 0.001f) ? acceleration : braking * acceleration / maxSpeed;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, desired, rate * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = -1f;
            else
                _verticalVelocity += gravity * dt;

            Vector3 motion = _planarVelocity;
            motion.y = _verticalVelocity;
            _controller.Move(motion * dt);

            if (_planarVelocity.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(_planarVelocity.normalized, Vector3.up);
                hull.rotation = Quaternion.Slerp(hull.rotation, target, rotationSpeed * dt);
            }
        }
    }
}
```

#### 3. TankAiming.cs
Rotates the turret toward the player's pointer. Syncs the angle to other clients using a networked variable.

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class TankAiming : NetworkBehaviour
    {
        [SerializeField] private Transform turret;
        [SerializeField] private float remoteSmoothing = 15f;

        public NetworkVariable<float> TurretYaw = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private TankInput _input;

        private void Awake() => _input = GetComponent<TankInput>();

        private void Update()
        {
            if (turret == null) return;

            if (IsOwner && _input != null)
            {
                if (_input.TryGetAimPoint(Camera.main, out Vector3 aimPoint))
                {
                    Vector3 toAim = aimPoint - turret.position;
                    toAim.y = 0f;
                    if (toAim.sqrMagnitude > 0.001f)
                    {
                        TurretYaw.Value = Quaternion.LookRotation(toAim, Vector3.up).eulerAngles.y;
                    }
                }
            }

            Quaternion targetRotation = Quaternion.Euler(0f, TurretYaw.Value, 0f);
            if (IsOwner)
                turret.rotation = targetRotation;
            else
                turret.rotation = Quaternion.Slerp(turret.rotation, targetRotation, remoteSmoothing * Time.deltaTime);
        }

        public Vector3 FireDirection => turret != null ? turret.forward : transform.forward;
    }
}
```

#### 4. TankShooter.cs
Requests the server to spawn a bullet via an RPC (Remote Procedure Call).

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class TankShooter : NetworkBehaviour
    {
        [SerializeField] private GameObject bulletPrefab;
        [SerializeField] private Transform firePoint;
        [SerializeField] private float fireRate = 0.3f;
        [SerializeField] private int bulletDamage = 35;
        [SerializeField] private GameObject muzzleFlashPrefab;

        private TankInput _input;
        private TankAiming _aiming;
        private TankColor _color;
        private float _nextFireTime;

        private void Awake()
        {
            _input = GetComponent<TankInput>();
            _aiming = GetComponent<TankAiming>();
            _color = GetComponent<TankColor>();
        }

        private void Update()
        {
            if (!IsOwner || _input == null) return;

            if (_input.FireHeld && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + fireRate;
                Vector3 origin = firePoint != null ? firePoint.position : transform.position;
                Vector3 direction = _aiming != null ? _aiming.FireDirection : transform.forward;

                FireRpc(origin, direction);
            }
        }

        [Rpc(SendTo.Server)]
        private void FireRpc(Vector3 origin, Vector3 direction)
        {
            if (bulletPrefab == null) return;

            GameObject bulletObj = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(direction, Vector3.up));
            Color tint = _color != null ? _color.CurrentTint : Color.white;

            Bullet bullet = bulletObj.GetComponent<Bullet>();
            if (bullet != null)
                bullet.Configure(direction, OwnerClientId, bulletDamage, tint);

            bulletObj.GetComponent<NetworkObject>().Spawn();
            MuzzleRpc(origin);
        }

        [Rpc(SendTo.Everyone)]
        private void MuzzleRpc(Vector3 position)
        {
            if (muzzleFlashPrefab != null)
                Instantiate(muzzleFlashPrefab, position, Quaternion.identity);
        }
    }
}
```

#### 5. TankHealth.cs
Tracks damage and handles player elimination (Server-Authoritative).

```csharp
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class TankHealth : NetworkBehaviour
    {
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private GameObject deathExplosionPrefab;
        [SerializeField] private GameObject[] visualsToHide;

        private NetworkVariable<int> Health = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private bool _isDead;

        public NetworkVariable<int> HealthVar => Health;
        public int MaxHealth => maxHealth;

        public override void OnNetworkSpawn()
        {
            if (IsServer) Health.Value = maxHealth;
        }

        public void TakeDamage(int amount, ulong attacker)
        {
            if (!IsServer || _isDead) return;

            Health.Value = Mathf.Max(0, Health.Value - amount);

            if (Health.Value <= 0)
            {
                _isDead = true;
                DieRpc();

                if (GameManager.Instance != null)
                    GameManager.Instance.OnTankEliminated(OwnerClientId);

                StartCoroutine(DespawnAfterDelay());
            }
        }

        private IEnumerator DespawnAfterDelay()
        {
            yield return new WaitForSeconds(0.1f);
            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn();
        }

        [Rpc(SendTo.Everyone)]
        private void DieRpc()
        {
            if (deathExplosionPrefab != null)
                Instantiate(deathExplosionPrefab, transform.position, Quaternion.identity);

            if (visualsToHide != null)
            {
                foreach (var go in visualsToHide)
                {
                    if (go != null) go.SetActive(false);
                }
            }
        }
    }
}
```

#### 6. Bullet.cs
Handles physical translation and collision checks. Runs only on the Server to calculate outcomes.

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class Bullet : NetworkBehaviour
    {
        [SerializeField] private float speed = 35f;
        [SerializeField] private float maxRange = 100f;
        [SerializeField] private float timeToLive = 3f;
        [SerializeField] private Renderer bulletRenderer;
        [SerializeField] private GameObject impactExplosionPrefab;

        private NetworkVariable<Color> TintColor = new NetworkVariable<Color>(
            Color.white, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private Vector3 _direction;
        private ulong _shooterClientId;
        private int _damage;
        private Vector3 _spawnPosition;
        private float _spawnTime;

        public void Configure(Vector3 direction, ulong shooterClientId, int damage, Color tint)
        {
            _direction = direction.normalized;
            _shooterClientId = shooterClientId;
            _damage = damage;
            TintColor.Value = tint;
        }

        public override void OnNetworkSpawn()
        {
            ApplyTint(TintColor.Value);
            TintColor.OnValueChanged += (_, next) => ApplyTint(next);

            if (IsServer)
            {
                _spawnPosition = transform.position;
                _spawnTime = Time.time;
            }
        }

        private void ApplyTint(Color color)
        {
            if (bulletRenderer == null) return;
            bulletRenderer.material.color = color;
            if (bulletRenderer.material.HasProperty("_EmissionColor"))
                bulletRenderer.material.SetColor("_EmissionColor", color);
        }

        private void Update()
        {
            if (!IsServer) return;

            transform.position += _direction * speed * Time.deltaTime;

            bool outOfRange = Vector3.Distance(_spawnPosition, transform.position) > maxRange;
            bool expired = Time.time - _spawnTime > timeToLive;
            if (outOfRange || expired) DespawnBullet();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsServer) return;

            if (other.GetComponentInParent<Bullet>() != null) return;

            TankHealth health = other.GetComponentInParent<TankHealth>();
            if (health != null)
            {
                if (health.OwnerClientId == _shooterClientId) return;

                health.TakeDamage(_damage, _shooterClientId);
                ImpactRpc(transform.position);
                DespawnBullet();
                return;
            }

            if (other.isTrigger) return;
            if (other.gameObject.name.ToLower().Contains("ground") || other.gameObject.name.ToLower().Contains("floor")) return;

            ImpactRpc(transform.position);
            DespawnBullet();
        }

        private void DespawnBullet()
        {
            if (NetworkObject != null && NetworkObject.IsSpawned)
                NetworkObject.Despawn();
        }

        [Rpc(SendTo.Everyone)]
        private void ImpactRpc(Vector3 position)
        {
            if (impactExplosionPrefab != null)
                Instantiate(impactExplosionPrefab, position, Quaternion.identity);
        }
    }
}
```

#### 7. TankPalette.cs (ScriptableObject)
Allows designing color palettes directly inside the Unity Inspector.

```csharp
using UnityEngine;

namespace TankRemake
{
    [CreateAssetMenu(menuName = "TankRemake/Tank Palette", fileName = "TankPalette")]
    public class TankPalette : ScriptableObject
    {
        [System.Serializable]
        public class Entry
        {
            public Material tankMaterial;
            public Color tint = Color.white;
        }

        public Entry[] entries;

        public Entry Get(int index)
        {
            if (entries == null || entries.Length == 0) return null;
            return entries[Mathf.Clamp(index, 0, entries.Length - 1)];
        }
    }
}
```

#### 8. TankColor.cs
Listens for changes to the synced color variable and automatically applies the correct material on all client screens.

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class TankColor : NetworkBehaviour
    {
        [SerializeField] private TankPalette palette;
        [SerializeField] private Renderer[] coloredRenderers;

        public NetworkVariable<int> ColorIndex = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public Color CurrentTint
        {
            get
            {
                var entry = palette != null ? palette.Get(ColorIndex.Value) : null;
                return entry != null ? entry.tint : Color.white;
            }
        }

        public override void OnNetworkSpawn()
        {
            ColorIndex.OnValueChanged += OnColorIndexChanged;
            ApplyColor();
        }

        public override void OnNetworkDespawn() => ColorIndex.OnValueChanged -= OnColorIndexChanged;

        private void OnColorIndexChanged(int prev, int next) => ApplyColor();

        private void ApplyColor()
        {
            if (palette == null || coloredRenderers == null) return;
            var entry = palette.Get(ColorIndex.Value);
            if (entry == null || entry.tankMaterial == null) return;

            foreach (var r in coloredRenderers)
            {
                if (r != null) r.material = entry.tankMaterial;
            }
        }
    }
}
```

#### 9. CameraFollow.cs
A simple, non-networked camera script that points down at a target.

```csharp
using UnityEngine;

namespace TankRemake
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 18f, -12f);
        public float smooth = 8f;

        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smooth * Time.deltaTime);
            transform.LookAt(target);
        }

        public void SetTarget(Transform t) => target = t;
    }
}
```

#### 10. LocalPlayerSetup.cs
Connects a newly spawned local player tank to the scene's Camera and HUD on client startup.

```csharp
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class LocalPlayerSetup : NetworkBehaviour
    {
        [SerializeField] private Transform cameraTarget;

        public override void OnNetworkSpawn()
        {
            if (!IsOwner) return;

            if (cameraTarget == null) cameraTarget = transform;

            CameraFollow follow = FindFirstObjectByType<CameraFollow>();
            if (follow != null) follow.SetTarget(cameraTarget);

            GameHUD hud = FindFirstObjectByType<GameHUD>();
            TankHealth health = GetComponent<TankHealth>();
            if (hud != null && health != null) hud.Bind(health);
        }
    }
}
```

#### 11. TankDust.cs
Emits driving dust particles based on observed movement speed.

```csharp
using UnityEngine;

namespace TankRemake
{
    public class TankDust : MonoBehaviour
    {
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private float speedThreshold = 1.5f;

        private Vector3 _lastPosition;
        private bool _emitting;

        private void Start()
        {
            _lastPosition = transform.position;
            if (dust != null)
            {
                var em = dust.emission;
                em.enabled = false;
            }
        }

        private void Update()
        {
            if (dust == null) return;

            Vector3 delta = transform.position - _lastPosition;
            delta.y = 0f;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;

            bool shouldEmit = speed > speedThreshold;
            if (shouldEmit != _emitting)
            {
                _emitting = shouldEmit;
                var em = dust.emission;
                em.enabled = _emitting;
                if (_emitting) dust.Play();
            }
        }
    }
}
```

---

### Step 5: Preparing the Multiplayer Scene (`GameLevel`)

Now we build the scene where the action happens.

#### A. Environmental Foundation
1. Create a new empty scene named `GameLevel`.
2. Add a **3D Plane** named `Ground` at `(0, 0, 0)` with a scale of `(6, 1, 6)` (creating a flat 60x60 play space). Assign a dark neutral material to it.
3. Place some simple 3D Cubes around the edges of the ground plane to act as boundaries so players don't drive off, and scatter several cubes near the center of the plane to act as obstacles (rocks/walls). Make sure these obstacles have **Box Colliders** or **Mesh Colliders** attached!
4. Create three empty GameObjects in the scene to act as spawn points:
   * `SpawnPoint_0` at `(-12, 0, -12)`
   * `SpawnPoint_1` at `(12, 0, -12)`
   * `SpawnPoint_2` at `(0, 0, 14)`
5. Point your scene's **Main Camera** down at the ground and attach the `CameraFollow` script to it.

---

### Step 6: Setting up the Network Managers

We need scripts that orchestrate the connection flow and spawn players on match start.

#### 1. RelayConnection.cs
Initializes Unity Services and establishes connections using the modern high-level Sessions API.

```csharp
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace TankRemake
{
    public class RelayConnection : MonoBehaviour
    {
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
```

#### 2. GameManager.cs
Spawns each player's tank on the server, tracks active players, and declares the winner.

```csharp
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace TankRemake
{
    public class GameManager : NetworkBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static event System.Action<bool> OnMatchOver;

        [SerializeField] private GameObject playerTankPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private TankPalette palette;

        public NetworkVariable<int> AliveCount = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly Dictionary<ulong, NetworkObject> _aliveTanks = new Dictionary<ulong, NetworkObject>();
        private bool _matchStarted;

        private void Awake() => Instance = this;

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        [Rpc(SendTo.Server)]
        public void RequestStartMatchRpc()
        {
            if (_matchStarted) return;
            _matchStarted = true;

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
            if (playerTankPrefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

            Transform spawn = spawnPoints[index % spawnPoints.Length];
            GameObject tank = Instantiate(playerTankPrefab, spawn.position, spawn.rotation);

            NetworkObject netObj = tank.GetComponent<NetworkObject>();
            netObj.SpawnWithOwnership(clientId);

            TankColor color = tank.GetComponent<TankColor>();
            if (color != null) color.ColorIndex.Value = index;

            _aliveTanks[clientId] = netObj;
        }

        public void OnTankEliminated(ulong clientId)
        {
            if (!IsServer) return;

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
```

#### B. Assembling the Scene Managers
1. In your `GameLevel` scene, create an empty GameObject named `NetworkManager`.
   * Add the **NetworkManager** component.
   * Add the **UnityTransport** component.
   * In the `NetworkManager` component settings under *NetworkConfig*, assign **UnityTransport** as the *Network Transport* field.
   * Under the *Network Prefabs* list, click the `+` button twice to add two slots. Drag your **PlayerTank** prefab and your **Bullet** prefab into these slots. (This register's them with NGO's spawn system).
2. Create an empty GameObject named `RelayConnection` and attach your `RelayConnection` script to it.
3. Create an empty GameObject named `GameManager`.
   * Add the **NetworkObject** component (this ensures the GameManager can send and receive networked RPCs).
   * Add your `GameManager` script to it.
   * In the Inspector, drag the **PlayerTank** prefab into the *Player Tank Prefab* field.
   * Drag your three scene spawn points (`SpawnPoint_0`, `_1`, `_2`) into the *Spawn Points* array.
   * Create your custom color materials and build a **TankPalette** asset using the *Create > TankRemake > Tank Palette* menu, then drag that asset into the *Palette* slot of both the `GameManager` and the `PlayerTank` prefab.

---

### Step 7: Creating the UI Overlay (Canvas & Scripts)

We need user interfaces for joining a game, seeing player status, and announcing winners.

#### 1. ConnectUI.cs
Connects UI buttons and input fields to the connection scripts.

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankRemake
{
    public class ConnectUI : MonoBehaviour
    {
        [SerializeField] private RelayConnection relay;
        [SerializeField] private GameObject connectPanel;
        [SerializeField] private Button createButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_InputField codeInput;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private TMP_Text roomCodeText;
        [SerializeField] private Button startButton;

        private void Awake()
        {
            if (createButton != null) createButton.onClick.AddListener(OnCreateClicked);
            if (joinButton != null) joinButton.onClick.AddListener(OnJoinClicked);
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);

            if (relay != null) relay.OnStatus += OnStatus;

            if (lobbyPanel != null) lobbyPanel.SetActive(false);
            if (connectPanel != null) connectPanel.SetActive(true);
        }

        private void OnDestroy()
        {
            if (relay != null) relay.OnStatus -= OnStatus;
        }

        private void OnCreateClicked() => relay?.CreateGame();

        private void OnJoinClicked()
        {
            if (relay != null && codeInput != null) relay.JoinGame(codeInput.text);
        }

        private void OnStartClicked() => GameManager.Instance?.RequestStartMatchRpc();

        private void OnStatus(string message)
        {
            if (statusText != null) statusText.text = message;

            if (relay != null && relay.IsHost)
            {
                if (connectPanel != null) connectPanel.SetActive(false);
                if (lobbyPanel != null) lobbyPanel.SetActive(true);
                if (roomCodeText != null) roomCodeText.text = "Room code: " + relay.JoinCode;
                if (startButton != null) startButton.gameObject.SetActive(true);
            }
        }
    }
}
```

#### 2. GameHUD.cs
Keeps the health bar and live player counts up to date on your screen.

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankRemake
{
    public class GameHUD : MonoBehaviour
    {
        [SerializeField] private Image healthFill;
        [SerializeField] private TMP_Text aliveText;

        private TankHealth _boundHealth;

        public void Bind(TankHealth health) => _boundHealth = health;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AliveCount.OnValueChanged += OnAliveCountChanged;
                UpdateAliveText(GameManager.Instance.AliveCount.Value);
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.AliveCount.OnValueChanged -= OnAliveCountChanged;
        }

        private void OnAliveCountChanged(int prev, int next) => UpdateAliveText(next);

        private void UpdateAliveText(int count)
        {
            if (aliveText != null) aliveText.text = "Players alive: " + count;
        }

        private void Update()
        {
            if (_boundHealth != null && healthFill != null)
            {
                float max = Mathf.Max(1, _boundHealth.MaxHealth);
                healthFill.fillAmount = (float)_boundHealth.HealthVar.Value / max;
            }
        }
    }
}
```

#### 3. GameOverUI.cs
Listens for the end-of-match state and displays outcomes.

```csharp
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TankRemake
{
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        private void OnEnable() => GameManager.OnMatchOver += ShowResult;
        private void OnDisable() => GameManager.OnMatchOver -= ShowResult;

        private void ShowResult(bool won)
        {
            if (panel != null) panel.SetActive(true);
            if (resultText != null)
            {
                resultText.text = won ? "YOU WIN" : "YOU LOSE";
                resultText.color = won ? Color.green : Color.red;
            }
        }

        private void OnBackClicked()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.Shutdown();

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
```

#### C. Designing the UI Hierarchy
1. Create a **Canvas** named `ConnectCanvas`. Add your `ConnectUI` script to it.
   * Inside `ConnectCanvas`, create a child Panel named `ConnectPanel`. Add a title Text component, a *Create Game* Button, a TextMeshPro Input Field (for typing in lobby codes), a *Join Game* Button, and a small Status Text field. Wire these objects to your `ConnectUI` fields in the Inspector.
   * Create a second child Panel inside `ConnectCanvas` named `LobbyPanel`. Add a Room Code Text component and a *Start Match* Button. Assign these to your `ConnectUI` fields.
2. Create a second **Canvas** named `HUDCanvas`. Add your `GameHUD` script to it.
   * Add a slider or a horizontal-filled image to represent a health bar, and a TextMeshPro component to show the player count. Wire these references to your `GameHUD` script in the Inspector.
3. Create a third **Canvas** named `GameOverCanvas`. Add your `GameOverUI` script to it.
   * Create a child Panel named `GameOverPanel`, a title Text component (for displaying "YOU WIN" or "YOU LOSE"), and a *Back* Button. Wire these references to your `GameOverUI` script.
4. Ensure there is a GameObject named `EventSystem` in your scene containing an **EventSystem** component and an **InputSystemUIInputModule** component. (This allows you to click buttons using the modern Input System).

---

### Step 8: Play-Testing Your Completed Game!

To test your new multiplayer game with multiple players:

1. Open your **Build Settings** (File > Build Settings). Add your `GameLevel` scene as the active startup scene.
2. Build a standalone application copy of your game (File > Build and Run).
3. Keep the standalone game copy open, and also keep your Unity Editor open.
4. In one of the instances (e.g., the standalone copy), click **CREATE GAME**. The game will communicate with the Unity Cloud Services, reserve a Relay server room, and display a unique **Join Code** (e.g., `H8K9P`).
5. In your second instance (e.g., the Unity Editor), type that **Join Code** into the input field and click **JOIN GAME**.
6. Once the client has successfully joined, the Host can click **START MATCH**.
7. The server will spawn both tanks, assign distinct materials/colors from your custom palette, and link each local tank to its respective screen. You are now playing your fully synchronized, cloud-relayed, internet-playable tank game!
