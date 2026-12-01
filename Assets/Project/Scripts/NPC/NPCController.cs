using UnityEngine;

public class NPCController : MonoBehaviour
{
    private Animator animator;

    void Start()
    {
        animator = GetComponent<Animator>();
        animator.SetBool("isWalking", false);
        Invoke(nameof(StartWalking), 3f);
    }

    void StartWalking()
    {
        animator.SetBool("isWalking", true);
    }
}