using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(20)]
[RequireComponent(typeof(EnemyFieldController))]
public sealed class FieldEnemyLocomotionVisual : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField, Min(0.1f)] private float strideSpeed = 2f;
    [SerializeField, Min(1f)] private float maxHopRate = 1.3f;

    private static readonly int Moving = Animator.StringToHash("Moving");
    private static readonly int HopRate = Animator.StringToHash("HopRate");
    private Vector3 previousPosition;

    private void OnEnable() => previousPosition = transform.position;

    private void Update()
    {
        Vector3 delta = transform.position - previousPosition;
        previousPosition = transform.position;
        if (!animator) return;

        delta.y = 0f;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        bool moving = !FieldPauseState.IsPaused && speed > 0.08f;
        animator.SetBool(Moving, moving);
        if (moving)
            animator.SetFloat(HopRate, Mathf.Clamp(speed / strideSpeed, 0.75f, maxHopRate));
    }

    private void OnDisable()
    {
        if (animator && animator.isActiveAndEnabled) animator.SetBool(Moving, false);
    }
}
