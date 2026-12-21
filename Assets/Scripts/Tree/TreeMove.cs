using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(Rigidbody2D))]
public class TreeMove : MonoBehaviour
{
    [Header("이동 설정")]
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float minWaitTime = 1f;
    [SerializeField] private float maxWaitTime = 3f;
    [SerializeField] private float arriveDistance = 0.2f;

    [Header("나무끼리 충돌 시 방향 전환")]
    [SerializeField] private string treeTag = "Tree";
    [SerializeField] private float reverseDistance = 2.5f;   // 반대 방향으로 잡을 목표 거리
    [SerializeField] private float turnCooldown = 0.25f;

    private Rigidbody2D _rb;
    private TreeSpawnZone2D _homeZone;
    private Vector2 _targetPos;
    private float _waitTimer;

    private int _treeLayer = -1;
    private bool _hasTarget;
    private bool _isStopped;
    private Vector2 _lastMoveDir = Vector2.right;
    private float _turnCooldownTimer;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();

    }

    public void Initialize(TreeSpawnZone2D zone)
    {
        _homeZone = zone;
        PickNewTarget();
    }

    private void FixedUpdate()
    {
        if (_turnCooldownTimer > 0f)
            _turnCooldownTimer -= Time.fixedDeltaTime;
        if (_isStopped || _homeZone == null)
        {
            _rb.linearVelocity = Vector2.zero;
            return;
        }



        Bounds b = _homeZone.ZoneBounds;
        Vector2 current = _rb.position;

        if (!b.Contains(current))
        {
            MoveTowards(b.ClosestPoint(current));
            return;
        }

        if (!_hasTarget)
        {
            _rb.linearVelocity = Vector2.zero;
            _waitTimer -= Time.fixedDeltaTime;
            if (_waitTimer <= 0f)
                PickNewTarget();
            return;
        }

        if (Vector2.Distance(current, _targetPos) <= arriveDistance)
        {
            _rb.linearVelocity = Vector2.zero;
            _hasTarget = false;
            _waitTimer = Random.Range(minWaitTime, maxWaitTime);
            return;
        }

        MoveTowards(_targetPos);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_isStopped || _turnCooldownTimer > 0f) return;
        if (!collision.gameObject.CompareTag(treeTag)) return;

        // 1. 현재 이동 방향의 정반대 (멈춰 있었으면 상대 반대 방향 fallback)
        Vector2 currentDir = _rb.linearVelocity.sqrMagnitude > 0.01f
            ? _rb.linearVelocity.normalized
            : _lastMoveDir;

        Vector2 oppositeDir = -currentDir;
        if (oppositeDir.sqrMagnitude < 0.01f)
            oppositeDir = (_rb.position - (Vector2)collision.transform.position).normalized;

        oppositeDir.Normalize();

        // 2. 반대 방향의 목표 좌표를 잡고 스폰 존 안으로 클램프
        Vector2 candidateTarget = _rb.position + oppositeDir * reverseDistance;
        if (_homeZone != null)
        {
            Bounds b = _homeZone.ZoneBounds;
            candidateTarget.x = Mathf.Clamp(candidateTarget.x, b.min.x, b.max.x);
            candidateTarget.y = Mathf.Clamp(candidateTarget.y, b.min.y, b.max.y);
        }

        _targetPos = candidateTarget;
        _hasTarget = true;
        _turnCooldownTimer = turnCooldown;

        // 즉시 반대 속도로 전환 (원치 않으면 이 줄을 빼고 다음 FixedUpdate부터 전환)
        _rb.linearVelocity = oppositeDir * moveSpeed;
    }

    private bool IsTreeObject(GameObject other)
    {
        bool tagMatch = !string.IsNullOrEmpty(treeTag) && other.CompareTag(treeTag);
        bool layerMatch = _treeLayer != -1 && other.layer == _treeLayer;
        return tagMatch || layerMatch;
    }

    private void MoveTowards(Vector2 destination)
    {
        Vector2 dir = (destination - _rb.position).normalized;
        _rb.linearVelocity = dir * moveSpeed;
    }

    private void PickNewTarget()
    {
        Bounds b = _homeZone.ZoneBounds;
        _targetPos = new Vector2(
            Random.Range(b.min.x, b.max.x),
            Random.Range(b.min.y, b.max.y)
        );
        _hasTarget = true;
    }

    public void SetStopped(bool stopped)
    {
        _isStopped = stopped;
        if (stopped) _rb.linearVelocity = Vector2.zero;
    }

    private void OnDrawGizmos()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying || !_hasTarget) return;

        Handles.color = Color.yellow;
        Handles.DrawDottedLine(transform.position, _targetPos, 4f);
        Handles.DrawSolidDisc(_targetPos, Vector3.forward, 0.15f);
#endif
    }
}