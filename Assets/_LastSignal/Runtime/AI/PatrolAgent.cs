using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace LastSignal
{
    /// <summary>
    /// PLACEHOLDER behaviour demo, not a final creature design. Senses the player (sight cone with line of sight,
    /// plus hearing that is larger while sprinting), and drives a NavMeshAgent from <see cref="PatrolBrain"/> state.
    /// Contact deals light damage and a push, then the agent always returns home. Optional via the pause menu.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class PatrolAgent : MonoBehaviour
    {
        [SerializeField] Transform[] waypoints = new Transform[0];
        [Tooltip("World-space territory. A NavMesh is built for it at load with the engine's built-in NavMeshBuilder.")]
        [SerializeField] Bounds territory = new Bounds(Vector3.zero, Vector3.zero);
        [SerializeField] LayerMask navMeshGeometry = ~(1 << 2);
        [SerializeField] PatrolTuning tuning = new PatrolTuning();
        [Header("Senses")]
        [SerializeField] float viewDistance = 12f;
        [SerializeField] float viewAngle = 110f;
        [SerializeField] float hearingRadiusSprinting = 7f;
        [SerializeField] float hearingRadiusWalking = 2.5f;
        [SerializeField] float eyeHeight = 0.8f;
        [SerializeField] LayerMask sightBlockers = ~0;
        [Header("Movement")]
        [SerializeField] float patrolSpeed = 2.2f;
        [SerializeField] float investigateSpeed = 3f;
        [Tooltip("Slower than the player's sprint so a pursuit can always be escaped.")]
        [SerializeField] float pursueSpeed = 5.2f;
        [Header("Contact")]
        [SerializeField] float contactDistance = 1.4f;
        [SerializeField] float contactDamage = 10f;
        [SerializeField] float knockback = 8f;
        [Header("Presentation")]
        [SerializeField] TextMesh stateLabel;
        [SerializeField] Renderer body;
        [SerializeField] Material calmMaterial;
        [SerializeField] Material alertMaterial;

        GameSession session;
        NavMeshAgent agent;
        PatrolBrain brain;
        Vector3 homePosition;
        Quaternion homeRotation;
        Vector3 lastKnownPosition;
        int waypointIndex;
        bool useNavMesh;
        NavMeshDataInstance navMeshInstance;

        public PatrolState State => brain?.State ?? PatrolState.Patrol;
        public PatrolBrain Brain => brain;
        public Vector3 HomePosition => homePosition;
        public bool UsesNavMesh => useNavMesh;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            brain = new PatrolBrain(tuning);
            brain.Transitioned += OnTransitioned;
            homePosition = transform.position;
            homeRotation = transform.rotation;
            BuildTerritoryNavMesh();
        }

        void BuildTerritoryNavMesh()
        {
            if (territory.size == Vector3.zero) return;
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(territory, navMeshGeometry, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, territory, Vector3.zero, Quaternion.identity);
            if (data != null) navMeshInstance = NavMesh.AddNavMeshData(data);
        }

        void Start()
        {
            // The agent component is authored disabled so it never initialises before its NavMesh exists.
            agent.enabled = true;
            if (agent.enabled && agent.isOnNavMesh) agent.Warp(homePosition);
            useNavMesh = agent.enabled && agent.isOnNavMesh;
            if (!useNavMesh)
            {
                Debug.LogWarning("[LastSignal] PatrolAgent found no NavMesh in its territory; using direct steering instead.", this);
                agent.enabled = false;
            }
            UpdateLabel();
        }

        void OnDestroy()
        {
            if (brain != null) brain.Transitioned -= OnTransitioned;
            if (navMeshInstance.valid) navMeshInstance.Remove();
        }

        public void Bind(GameSession owner) => session = owner;

        public void SetActiveByOption(bool active)
        {
            if (gameObject.activeSelf == active) return;
            if (!active) ResetToHome();
            gameObject.SetActive(active);
        }

        public void ResetToHome()
        {
            if (useNavMesh && agent.enabled && agent.isOnNavMesh) agent.Warp(homePosition);
            else transform.position = homePosition;
            transform.rotation = homeRotation;
            brain.Reset();
            waypointIndex = 0;
            UpdateLabel();
        }

        void Update()
        {
            if (session == null) return;
            var running = session.Mode == GameMode.Playing;
            if (useNavMesh) agent.isStopped = !running;
            if (!running) return;

            var player = session.Player;
            var toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f; // compare on the ground plane; the capsule's centre sits above the player's feet
            var noticed = Senses(player, toPlayer);
            if (noticed) lastKnownPosition = player.transform.position;

            var contact = brain.State == PatrolState.Pursue && toPlayer.sqrMagnitude <= contactDistance * contactDistance;
            if (contact)
            {
                session.State.Survival.Damage(contactDamage, Time.time);
                player.AddImpulse(toPlayer.normalized * knockback);
                session.Feedback.Damage($"Something slams into you! (-{contactDamage:0} health). It backs off.");
            }

            var homeOffset = transform.position - homePosition;
            homeOffset.y = 0f;
            brain.Tick(Time.deltaTime, new PatrolSenses(noticed, homeOffset.magnitude, AtDestination(), contact));
            Drive(player.transform.position);
        }

        bool Senses(PlayerController player, Vector3 toPlayer)
        {
            var distance = toPlayer.magnitude;
            var hearing = player.IsSprinting ? hearingRadiusSprinting : hearingRadiusWalking;
            if (distance <= hearing) return true;
            if (distance > viewDistance) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > viewAngle * 0.5f) return false;
            var eye = transform.position + Vector3.up * eyeHeight;
            var target = player.transform.position + Vector3.up * 1f;
            if (Physics.Linecast(eye, target, out var hit, sightBlockers, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<PlayerController>() == player;
            return true;
        }

        bool AtDestination()
        {
            if (useNavMesh) return !agent.pathPending && agent.remainingDistance <= tuning.arriveDistance;
            return false; // direct steering resolves arrival in Drive
        }

        void Drive(Vector3 playerPosition)
        {
            Vector3 destination;
            float speed;
            switch (brain.State)
            {
                case PatrolState.Investigate: destination = lastKnownPosition; speed = investigateSpeed; break;
                case PatrolState.Pursue: destination = playerPosition; speed = pursueSpeed; break;
                case PatrolState.Return: destination = homePosition; speed = investigateSpeed; break;
                default:
                    if (waypoints.Length == 0) { destination = homePosition; speed = patrolSpeed; break; }
                    var wp = waypoints[waypointIndex];
                    var flat = wp.position - transform.position;
                    flat.y = 0f;
                    if (flat.magnitude <= tuning.arriveDistance) waypointIndex = (waypointIndex + 1) % waypoints.Length;
                    destination = waypoints[waypointIndex].position;
                    speed = patrolSpeed;
                    break;
            }

            if (useNavMesh)
            {
                agent.speed = speed;
                agent.SetDestination(destination);
                return;
            }
            var step = destination - transform.position;
            step.y = 0f;
            if (step.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(step), 360f * Time.deltaTime);
            transform.position += Vector3.ClampMagnitude(step.normalized * speed * Time.deltaTime, step.magnitude);
        }

        void OnTransitioned(PatrolState from, PatrolState to, string reason)
        {
            UpdateLabel();
            if (to == PatrolState.Investigate && session != null) session.Feedback.Info("Something in the undergrowth has noticed you.");
            Debug.Log($"[LastSignal] Patrol agent: {from} -> {to} ({reason})", this);
        }

        void UpdateLabel()
        {
            var state = brain?.State ?? PatrolState.Patrol;
            if (stateLabel != null)
            {
                string mark;
                switch (state)
                {
                    case PatrolState.Investigate: mark = "?  INVESTIGATING"; break;
                    case PatrolState.Pursue: mark = "!  PURSUING"; break;
                    case PatrolState.Return: mark = "...  RETURNING"; break;
                    default: mark = "PATROLLING"; break;
                }
                stateLabel.text = "PLACEHOLDER AGENT\n" + mark;
            }
            if (body != null && calmMaterial != null && alertMaterial != null)
                body.sharedMaterial = state == PatrolState.Pursue || state == PatrolState.Investigate ? alertMaterial : calmMaterial;
        }
    }
}
