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
        [SerializeField] private float followDistance = 2.5f;
        [SerializeField] private float runDistance = 6f;
        [SerializeField] private float walkSpeed = 1.8f;
        [SerializeField] private float runSpeed = 4.5f;
        [SerializeField] private float repathInterval = 0.3f;

        [Header("Idle Behaviour")]
        [SerializeField] private float sitDelay = 2f;
        [SerializeField] private float getUpSlack = 1.5f;
        [SerializeField] private Vector2 wanderIntervalRange = new Vector2(6f, 14f);
        [SerializeField] private float wanderRadius = 5f;
        [SerializeField] private float wanderPause = 2f;

        [Header("Catch-up")]
        [SerializeField] private float teleportDistance = 25f;
        [SerializeField] private float teleportBehind = 3f;
        [SerializeField] private float viewAngle = 70f;

        [Header("Danger Sense")]
        [SerializeField] private GriefEntity threat;
        [SerializeField] private float alertRange = 12f;
        [SerializeField] private float alertExitBuffer = 2f;
        [SerializeField] private float turnSpeed = 6f;
        [SerializeField] private float lookupInterval = 1f;

        [Header("Animation (Optional)")]
        [SerializeField] private Animator animator;

        public event Action OnAlertStart;
        public event Action OnAlertEnd;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int SittingHash = Animator.StringToHash("Sitting");
        private static readonly int AlertHash = Animator.StringToHash("Alert");

        private NavMeshAgent _agent;
        private NavMeshPath _wanderPath;
        private Camera _cam;
        private State _state = State.Follow;

        private float _repathTimer;
        private float _idleTimer;
        private float _wanderTimer;
        private float _pauseTimer;
        private float _targetLookupTimer;
        private float _threatLookupTimer;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.stoppingDistance = 0.1f;
            _agent.autoBraking = true;
            _wanderPath = new NavMeshPath();

            if (animator == null) animator = GetComponentInChildren<Animator>();
            ResetWanderTimer();
        }

        private void Start()
        {
            if (target == null) TryFindTarget();
            if (threat == null) threat = FindFirstObjectByType<GriefEntity>();
            _cam = Camera.main;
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
                _targetLookupTimer -= Time.deltaTime;
                if (_targetLookupTimer <= 0f)
                {
                    _targetLookupTimer = lookupInterval;
                    TryFindTarget();
                }
                if (target == null) return;
            }

            if (threat == null)
            {
                _threatLookupTimer -= Time.deltaTime;
                if (_threatLookupTimer <= 0f)
                {
                    _threatLookupTimer = lookupInterval;
                    threat = FindFirstObjectByType<GriefEntity>();
                }
            }

            if (!_agent.isOnNavMesh) return;

            float dist = Vector3.Distance(transform.position, target.position);

            if (TryCatchUp(dist))
                dist = Vector3.Distance(transform.position, target.position);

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

        private void TickFollow(float dist)
        {
            if (dist <= followDistance)
            {
                StopMoving();
                FaceTowards(target.position);

                _idleTimer += Time.deltaTime;
                if (_idleTimer >= sitDelay)
                    SetState(State.Sit);
                return;
            }

            _idleTimer = 0f;
            if (_agent.isStopped) _agent.isStopped = false;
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
                SetState(State.Follow);
                return;
            }

            _wanderTimer -= Time.deltaTime;
            if (_wanderTimer <= 0f)
            {
                ResetWanderTimer();
                TryStartWander();
            }
        }

        private void TickWander(float dist)
        {
            if (dist > wanderRadius * 1.5f)
            {
                SetState(State.Follow);
                return;
            }

            if (_agent.pathPending) return;
            if (_agent.hasPath && _agent.remainingDistance > _agent.stoppingDistance + 0.2f) return;

            StopMoving();
            _pauseTimer -= Time.deltaTime;
            if (_pauseTimer > 0f) return;

            SetState(State.Follow);
        }

        private void TickAlert()
        {
            if (threat != null)
                FaceTowards(threat.transform.position);
        }

        private void SetState(State next)
        {
            if (_state == next) return;

            State prev = _state;
            _state = next;

            if (prev == State.Sit && animator != null)
                animator.SetBool(SittingHash, false);
            else if (prev == State.Alert)
            {
                if (animator != null) animator.SetBool(AlertHash, false);
                OnAlertEnd?.Invoke();
            }

            switch (next)
            {
                case State.Follow:
                    _idleTimer = 0f;
                    _repathTimer = 0f;
                    _agent.isStopped = false;
                    break;

                case State.Sit:
                    StopMoving();
                    if (animator != null) animator.SetBool(SittingHash, true);
                    break;

                case State.Wander:
                    _idleTimer = 0f;
                    _agent.isStopped = false;
                    break;

                case State.Alert:
                    StopMoving();
                    if (animator != null) animator.SetBool(AlertHash, true);
                    OnAlertStart?.Invoke();
                    break;
            }
        }

        private bool TryStartWander()
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * wanderRadius;
            Vector3 candidate = target.position + new Vector3(offset.x, 0f, offset.y);

            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return false;

            if (Vector3.Distance(transform.position, hit.position) < 1f)
                return false;

            if (!_agent.CalculatePath(hit.position, _wanderPath) || _wanderPath.status != NavMeshPathStatus.PathComplete)
                return false;

            SetState(State.Wander);
            _agent.speed = walkSpeed;
            _agent.SetPath(_wanderPath);
            _pauseTimer = wanderPause;
            return true;
        }

        private void UpdateAlertState()
        {
            bool danger = false;
            if (threat != null)
            {
                float distToThreat = Vector3.Distance(transform.position, threat.transform.position);
                float threshold = _state == State.Alert ? alertRange + alertExitBuffer : alertRange;
                danger = distToThreat <= threshold;
            }

            if (danger && _state != State.Alert)
                SetState(State.Alert);
            else if (!danger && _state == State.Alert)
                SetState(State.Follow);
        }

        private bool TryCatchUp(float dist)
        {
            if (dist < teleportDistance) return false;
            if (PlayerCanSeeMe()) return false;

            if (_cam == null) _cam = Camera.main;
            Vector3 refForward = _cam != null ? _cam.transform.forward : target.forward;
            refForward = Vector3.ProjectOnPlane(refForward, Vector3.up);
            if (refForward.sqrMagnitude < 0.001f) refForward = target.forward;

            Vector3 behind = target.position - refForward.normalized * teleportBehind;
            if (!NavMesh.SamplePosition(behind, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                return false;

            if (!_agent.Warp(hit.position))
                return false;

            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
            _repathTimer = 0f;
            _idleTimer = 0f;

            // Leave Alert untouched so UpdateAlertState() right after cleanly exits or stays Alert
            if (_state != State.Alert)
                SetState(State.Follow);

            return true;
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
            if (_agent.hasPath) _agent.ResetPath();
            if (_agent.velocity.sqrMagnitude > 0.001f) _agent.velocity = Vector3.zero;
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