using System.Collections.Generic;
using UnityEngine;
using Project.Scripts.NPC;

public class NPC_Set_Wander : MonoBehaviour
{
    [SerializeField] private Dialog dialog;
    [SerializeField] private Animator animator;

    [Header("Waypoints")]
    public List<Transform> waypoints;
    public bool randomOrder = false;

    [Header("Movement")]
    public float moveSpeed = 1.5f;
    public float turnSpeed = 6f;
    public float minWait = 1;
    public float maxWait = 3;

    [Header("stuck detection")]
    public float blockedTime = 0.15f;
    [Tooltip("Vangnet als er geen CharacterController is")]
    public float stuckTime = 0.5f;
    private Vector3 lastPosition;
    private float stuckTimer;
    private float blockedTimer;

    [Header("Animation")]
    public float walkSpeedThreshold = 0.1f;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");

    private CharacterController controller;
    private List<Vector3> points = new List<Vector3>();
    private Vector3 targetPosition;
    private Vector3 lastFramePosition;
    private int currentIndex = -1;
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
        foreach (Transform waypoint in waypoints)
        {
            if (waypoint != null)
                points.Add(waypoint.position);
        }

        PickNewTarget();

        lastPosition = transform.position;
        lastFramePosition = transform.position;
    }

    void Update()
    {
        if (points.Count == 0) return;
        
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

        if (points.Count == 0) return;

        if (randomOrder && points.Count > 1)
        {
            int newIndex = currentIndex;
            while (newIndex == currentIndex)
            {
                newIndex = Random.Range(0, points.Count);
            }
            currentIndex = newIndex;
        }
        else
        {
            currentIndex = (currentIndex + 1) % points.Count;
        }

        Vector3 point = points[currentIndex];
        targetPosition = new Vector3(point.x, floorY, point.z);
    }
    
    public void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        List<Vector3> positions = new List<Vector3>();

        if (Application.isPlaying)
        {
            positions = points;
        }
        else
        {
            foreach (Transform waypoint in waypoints)
            {
                if (waypoint != null) positions.Add(waypoint.position);
            }
        }

        for (int i = 0; i < positions.Count; i++)
        {
            Gizmos.DrawWireSphere(positions[i], 0.3f);

            if (!randomOrder)
            {
                Gizmos.DrawLine(positions[i], positions[(i + 1) % positions.Count]);
            }
        }
    }
}