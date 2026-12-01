using UnityEngine;
using Project.Scripts.NPC;

public class NPC_Wander : MonoBehaviour
{
    [SerializeField] private Dialog dialog;
    [SerializeField] private Animator animator;

    [Header("Wander Area")]
    public float wanderWidth = 5;
    public float wanderDepth = 5;
    private Vector2 startingPosition;

    [Header("Movement")]
    public float moveSpeed = 1.5f;
    public float turnSpeed = 6f;
    public float minWait = 1;
    public float maxWait = 3;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");

    private Vector3 targetPosition;
    private float waitTimer;
    private float floorY;

    void Start()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (dialog == null)
            dialog = GetComponentInParent<Dialog>();
        if (dialog == null)
            dialog = GetComponentInChildren<Dialog>();

        floorY = transform.position.y;
        startingPosition = new Vector2(transform.position.x, transform.position.z);
        PickNewTarget();
    }

    void Update()
    {
        if (dialog != null && dialog.IsInteracting)
        {
            SetWalking(false);
            return;
        }

        if (waitTimer > 0)
        {
            SetWalking(false);
            waitTimer -= Time.deltaTime;
            return;
        }

        Vector3 direction = targetPosition - transform.position;

        if (direction.magnitude < 0.1f)
        {
            SetWalking(false);
            waitTimer = Random.Range(minWait, maxWait);
            PickNewTarget();
            return;
        }

        SetWalking(true);

        Quaternion lookRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, turnSpeed * Time.deltaTime);
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
    }

    private void SetWalking(bool value)
    {
        if (animator != null)
            animator.SetBool(IsWalkingHash, value);
    }

    void PickNewTarget()
    {
        float randomX = Random.Range(-wanderWidth / 2, wanderWidth / 2);
        float randomZ = Random.Range(-wanderDepth / 2, wanderDepth / 2);
        targetPosition = new Vector3(startingPosition.x + randomX, floorY, startingPosition.y + randomZ);
    }

    public void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Vector2 center = startingPosition;
        if (!Application.isPlaying)
        {
            center = new Vector2(transform.position.x, transform.position.z);
        }

        Gizmos.DrawWireCube(new Vector3(center.x, transform.position.y, center.y), new Vector3(wanderWidth, 0.1f, wanderDepth));
    }
}