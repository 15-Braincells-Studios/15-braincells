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

    [Header("Wall / stuck detection")]
    [Tooltip("Hoe lang (sec) hij tegen een muur mag duwen voordat hij stopt")]
    public float blockedTime = 0.15f;
    [Tooltip("Vangnet als er geen CharacterController is")]
    public float stuckTime = 0.5f;
    private Vector3 lastPosition;
    private float stuckTimer;
    private float blockedTimer;

    [Header("Animation")]
    [Tooltip("Vanaf deze snelheid (m/s) speelt de Walking-animatie")]
    public float walkSpeedThreshold = 0.1f;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");

    private CharacterController controller;
    private Vector3 targetPosition;
    private Vector3 lastFramePosition;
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

        controller = GetComponent<CharacterController>();

        floorY = transform.position.y;
        startingPosition = new Vector2(transform.position.x, transform.position.z);
        PickNewTarget();

        lastPosition = transform.position;
        lastFramePosition = transform.position;
    }

    void Update()
    {
        if (dialog != null && dialog.IsInteracting)
        {
            return;
        }
        
        if (waitTimer > 0)
        {
            waitTimer -= Time.deltaTime;
            stuckTimer = 0f;
            blockedTimer = 0f;
            lastPosition = transform.position;
            return;
        }
        
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;
        
        if (direction.magnitude < 0.1f)
        {
            StopAndWait();
            return;
        }

        float moved = (transform.position - lastPosition).magnitude;
        if (moved < moveSpeed * Time.deltaTime * 0.2f)
            stuckTimer += Time.deltaTime;
        else
            stuckTimer = 0f;

        lastPosition = transform.position;

        if (stuckTimer >= stuckTime)
        {
            StopAndWait();
            return;
        }
        
        Quaternion lookRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, turnSpeed * Time.deltaTime);
        
        Vector3 step = direction.normalized * moveSpeed * Time.deltaTime;
        if (step.magnitude > direction.magnitude)
            step = direction;

        if (controller != null)
        {
            CollisionFlags flags = controller.Move(step);
            if ((flags & CollisionFlags.Sides) != 0)
                blockedTimer += Time.deltaTime;
            else
                blockedTimer = 0f;

            if (blockedTimer >= blockedTime)
                StopAndWait();
        }
        else
        {
            transform.position += step;
        }
    }

    void LateUpdate()
    {
        float speed = (transform.position - lastFramePosition).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        SetWalking(speed > walkSpeedThreshold);
        lastFramePosition = transform.position;
    }

    private void StopAndWait()
    {
        waitTimer = Random.Range(minWait, maxWait);
        PickNewTarget();
    }

    private void SetWalking(bool value)
    {
        if (animator != null)
            animator.SetBool(IsWalkingHash, value);
    }

    void PickNewTarget()
    {
        stuckTimer = 0f;
        blockedTimer = 0f;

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