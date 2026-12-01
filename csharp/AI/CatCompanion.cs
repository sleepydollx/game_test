using System;
using UnityEngine;
using UnityEngine.AI;

namespace GriefHorror.Entity
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class CatCompanion : MonoBehaviour
    {
        private enum State { Follow, Sit, Wander, Alert }

        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Following")]
        [Tooltip("Cat stops and relaxes when this close to the player.")]
        [SerializeField] private float followDistance = 2.5f;
        [Tooltip("Past this distance the cat runs instead of walking.")]
        [SerializeField] private float runDistance = 6f;
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private float runSpeed = 4.5f;
        [SerializeField] private float repathInterval = 0.3f;

        [Header("Idle behaviour")]
        [Tooltip("Seconds standing near the player before sitting down.")]
        [SerializeField] private float sitDelay = 2f;
        [Tooltip("Extra distance the player must move before a sitting cat gets up.")]
        [SerializeField] private float getUpSlack = 1.5f;
        [SerializeField] private Vector2 wanderIntervalRange = new Vector2(6f, 14f);
        [SerializeField] private float wanderRadius = 5f;
        [SerializeField] private float wanderPause = 2f;

        [Header("Catch-up")]
        [Tooltip("If farther than this and out of the player's view, the cat teleports behind them.")]
        [SerializeField] private float teleportDistance = 25f;
        [SerializeField] private float teleportBehind = 3f;
        [Tooltip("Max angle from the camera forward that counts as 'player can see it'.")]
        [SerializeField] private float viewAngle = 70f;

        [Header("Danger sense")]
        [Tooltip("Optional. Found automatically if left empty.")]
        [SerializeField] private GriefEntity threat;
        [SerializeField] private float alertRange = 12f;
        [SerializeField] private float turnSpeed = 6f;

        [Header("Animation (optional)")]
        [SerializeField] private Animator animator;

        public event Action OnAlertStart;
        public event Action OnAlertEnd;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int SittingHash = Animator.StringToHash("Sitting");
        private static readonly int AlertHash = Animator.StringToHash("Alert");

        private NavMeshAgent _agent;
        private Camera _cam;
        private State _state = State.Follow;

        private float _repathTimer;
        private float _idleTimer;
        private float _wanderTimer;
        private float _pauseTimer;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.stoppingDistance = 0.1f;
            _agent.autoBraking = true;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (threat == null) threat = FindFirstObjectByType<GriefEntity>();
            TryFindTarget();
            ResetWanderTimer();
        }

        private void TryFindTarget()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
                target = player.transform;
        }

        private void Update()
        {
            if (target == null)
            {
                TryFindTarget();
                if (target == null) return;
            }

            if (!_agent.isOnNavMesh) return;

            float dist = Vector3.Distance(transform.position, target.position);

            TryCatchUp(dist);
            UpdateAlertState();

            switch (_state)
            {
                case State.Follow: TickFollow(dist); break;
                case State.Sit:    TickSit(dist);    break;
                case State.Wander: TickWander(dist); break;
                case State.Alert:  TickAlert();      break;
            }

            UpdateAnimator();
        }

        // ---------- States ----------

        private void TickFollow(float dist)
        {
            if (dist <= followDistance)
            {
                StopMoving();
                FaceTowards(target.position);

                _idleTimer += Time.deltaTime;
                if (_idleTimer >= sitDelay)
                    EnterSit();
                return;
            }

            _idleTimer = 0f;
            _agent.isStopped = false;
            _agent.speed = dist > runDistance ? runSpeed : walkSpeed;

            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = repathInterval;
                _agent.SetDestination(target.position);
            }
        }

        private void TickSit(float dist)
        {
            FaceTowards(target.position);

            if (dist > followDistance + getUpSlack)
            {
                ExitSit(State.Follow);
                return;
            }

            _wanderTimer -= Time.deltaTime;
            if (_wanderTimer <= 0f)
            {
                ResetWanderTimer();
                if (TryStartWander())
                    ExitSit(State.Wander);
            }
        }

        private void TickWander(float dist)
        {
            // Player moved on: stop exploring and catch up.
            if (dist > wanderRadius * 1.5f)
            {
                _state = State.Follow;
                _idleTimer = 0f;
                return;
            }

            if (_agent.pathPending) return;
            if (_agent.remainingDistance > _agent.stoppingDistance + 0.2f) return; // still walking

            StopMoving();
            _pauseTimer -= Time.deltaTime; // arrived: sniff around
            if (_pauseTimer > 0f) return;

            _state = State.Follow;
            _idleTimer = 0f;
        }

        private void TickAlert()
        {
            if (threat != null)
                FaceTowards(threat.transform.position);
        }

        // ---------- Transitions ----------

        private void EnterSit()
        {
            _state = State.Sit;
            StopMoving();
            if (animator != null) animator.SetBool(SittingHash, true);
        }

        private void ExitSit(State next)
        {
            _state = next;
            _idleTimer = 0f;
            _agent.isStopped = false;
            if (animator != null) animator.SetBool(SittingHash, false);
        }

        private bool TryStartWander()
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * wanderRadius;
            Vector3 candidate = target.position + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return false;

            _agent.isStopped = false;
            _agent.speed = walkSpeed;
            _agent.SetDestination(hit.position);
            _pauseTimer = wanderPause;
            return true;
        }

        private void UpdateAlertState()
        {
            bool danger = threat != null &&
                          Vector3.Distance(transform.position, threat.transform.position) <= alertRange;

            if (danger && _state != State.Alert)
            {
                if (_state == State.Sit && animator != null)
                    animator.SetBool(SittingHash, false);

                _state = State.Alert;
                StopMoving();
                if (animator != null) animator.SetBool(AlertHash, true);
                OnAlertStart?.Invoke(); // hook your hiss / growl sound here
            }
            else if (!danger && _state == State.Alert)
            {
                _state = State.Follow;
                _idleTimer = 0f;
                _agent.isStopped = false;
                if (animator != null) animator.SetBool(AlertHash, false);
                OnAlertEnd?.Invoke();
            }
        }

        // ---------- Helpers ----------

        private void TryCatchUp(float dist)
        {
            if (dist < teleportDistance) return;
            if (PlayerCanSeeMe()) return; // never pop in front of the player's eyes

            Vector3 behind = target.position - target.forward * teleportBehind;
            if (NavMesh.SamplePosition(behind, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
                _state = State.Follow;
                _idleTimer = 0f;
                if (animator != null) animator.SetBool(SittingHash, false);
            }
        }

        private bool PlayerCanSeeMe()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return false;

            Vector3 toCat = transform.position - _cam.transform.position;
            return Vector3.Angle(_cam.transform.forward, toCat) < viewAngle;
        }

        private void StopMoving()
        {
            if (!_agent.isStopped) _agent.isStopped = true;
            _agent.ResetPath();
        }

        private void FaceTowards(Vector3 worldPoint)
        {
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;

            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        private void ResetWanderTimer()
        {
            _wanderTimer = UnityEngine.Random.Range(wanderIntervalRange.x, wanderIntervalRange.y);
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetFloat(SpeedHash, _agent.velocity.magnitude);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, followDistance);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, alertRange);
        }
    }
}