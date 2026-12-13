using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BattleAttackFeedback : MonoBehaviour
{
    [SerializeField] private BaseController controller;
    [SerializeField] private Transform motionRoot;
    [SerializeField] private SkillData attackSkill;
    [SerializeField] private BattleMeleeFeedback meleeFeedback;
    [SerializeField, Min(0f)] private float lungeDistance = 0.45f;
    [SerializeField, Min(0.01f)] private float forwardTime = 0.14f;
    [SerializeField, Min(0f)] private float impactHoldTime = 0.06f;
    [SerializeField, Min(0.01f)] private float returnTime = 0.2f;
    [Tooltip("Zero uses the short lunge. For a bouncing attack, assign a ground-pivot visual as Motion Root.")]
    [SerializeField, Min(0f)] private float bounceHeight;

    private Sequence _sequence;
    private Vector3 _restPosition;
    private Quaternion _restRotation;
    private Vector3 _restScale;
    private bool _playing;

    public bool MatchesSkill(SkillData skill) => skill != null && skill == attackSkill;
    public bool UsesBounce => isActiveAndEnabled && bounceHeight > 0f;
    public bool UsesMeleeAnimation => isActiveAndEnabled && meleeFeedback != null && meleeFeedback.IsReady;

    public IEnumerator Play(Transform target, Action onImpact, Action onApproachComplete = null, Action onReturnStart = null)
    {
        if (_playing) yield break;
        if (controller == null) controller = GetComponent<BaseController>();
        if (UsesMeleeAnimation)
        {
            yield return meleeFeedback.Play(target, onImpact, onApproachComplete, onReturnStart);
            yield break;
        }
        if (!isActiveAndEnabled || motionRoot == null || controller == null
            || motionRoot == controller.transform || !motionRoot.IsChildOf(controller.transform)
            || motionRoot.GetComponentInChildren<Collider>(true) != null)
        {
            onImpact?.Invoke();
            yield break;
        }
        if (target == null || !CanContinue()) yield break;

        _restPosition = motionRoot.localPosition;
        _restRotation = motionRoot.localRotation;
        _restScale = motionRoot.localScale;
        _playing = true;
        var sequence = DOTween.Sequence().Pause();
        _sequence = sequence;
        try
        {
            void Impact()
            {
                if (target != null && target.gameObject.activeInHierarchy && CanContinue()) onImpact?.Invoke();
            }
            if (UsesBounce)
                AppendBounce(sequence, target, Impact);
            else
                AppendLunge(sequence, target, Impact);

            sequence.SetLink(motionRoot.gameObject, LinkBehaviour.KillOnDisable);
            sequence.OnKill(() =>
            {
                if (_sequence != sequence) return;
                _sequence = null;
                RestorePose();
            });
            sequence.Play();

            while (sequence.IsActive())
            {
                // The struck enemy may disappear after impact; recovery must still finish.
                if (!CanContinue()) yield break;
                yield return null;
            }
        }
        finally
        {
            if (_sequence == sequence) StopAndRestore();
        }
    }

    private void AppendLunge(Sequence sequence, Transform target, TweenCallback impact)
    {
        Vector3 direction = target.position - controller.transform.position;
        direction.y = 0f;
        float distance = Mathf.Min(Mathf.Max(0f, lungeDistance), direction.magnitude * 0.25f);
        Vector3 offset = motionRoot.parent.InverseTransformVector(direction.normalized * distance);
        sequence.Append(motionRoot.DOLocalMove(_restPosition + offset, Mathf.Max(0.01f, forwardTime))
            .SetEase(Ease.OutQuad));
        sequence.AppendCallback(impact);
        sequence.AppendInterval(Mathf.Max(0f, impactHoldTime));
        sequence.Append(motionRoot.DOLocalMove(_restPosition, Mathf.Max(0.01f, returnTime))
            .SetEase(Ease.OutSine));
    }

    private void AppendBounce(Sequence sequence, Transform target, TweenCallback impact)
    {
        // Stop the front of the body at the target. The formation and hit boxes stay at home.
        var collider = target.GetComponent<Collider>();
        float radius = collider != null && collider.enabled
            ? Mathf.Min(collider.bounds.extents.x, collider.bounds.extents.z) : 0.5f;
        Vector3 travel = target.position - motionRoot.position;
        travel.y = 0f;
        Vector3 offset = travel.normalized * Mathf.Max(0f, travel.magnitude - radius - 0.23f);
        Vector3 up = motionRoot.parent.InverseTransformVector(Vector3.up);
        Vector3 contact = _restPosition + motionRoot.parent.InverseTransformVector(offset) + up * 0.55f;

        Tween Arc(Vector3 from, Vector3 to, float height, float duration) =>
            DOVirtual.Float(0f, 1f, duration, t =>
            {
                if (motionRoot != null)
                    motionRoot.localPosition = Vector3.Lerp(from, to, t) + up * (4f * height * t * (1f - t));
            }).SetEase(Ease.Linear);

        Tween Shape(float x, float y, float z, float duration) =>
            motionRoot.DOScale(Vector3.Scale(_restScale, new Vector3(x, y, z)), duration);

        sequence.Append(Shape(1.18f, 0.65f, 1.23f, 0.14f).SetEase(Ease.InOutSine));
        if (travel.sqrMagnitude > 0.0001f)
            sequence.Join(motionRoot.DORotateQuaternion(Quaternion.LookRotation(travel), 0.14f));
        sequence.Append(Arc(_restPosition, contact, bounceHeight, forwardTime));
        sequence.Join(Shape(0.94f, 0.93f, 1.18f, forwardTime * 0.3f).SetEase(Ease.OutBack));
        sequence.AppendCallback(impact);
        sequence.Append(Shape(1.13f, 1.14f, 0.77f, impactHoldTime).SetEase(Ease.OutQuad));
        sequence.Append(Arc(contact, _restPosition, bounceHeight * 0.58f, returnTime));
        sequence.Join(Shape(0.95f, 1.1f, 0.96f, returnTime * 0.55f).SetEase(Ease.OutSine));
        sequence.Append(Shape(1.13f, 0.76f, 1.15f, 0.055f).SetEase(Ease.OutQuad));
        sequence.Append(motionRoot.DOScale(_restScale, 0.12f).SetEase(Ease.OutBack));
        sequence.Join(motionRoot.DOLocalRotateQuaternion(_restRotation, 0.12f));
    }

    private bool CanContinue()
    {
        return this != null && isActiveAndEnabled && motionRoot != null
            && motionRoot.gameObject.activeInHierarchy && controller != null
            && controller.data != null && !controller.isDead && controller.data.Hp > 0;
    }

    private void OnDisable()
    {
        StopAndRestore();
    }

    private void OnDestroy()
    {
        StopAndRestore();
    }

    private void StopAndRestore()
    {
        if (meleeFeedback != null) meleeFeedback.Cancel();
        var sequence = _sequence;
        _sequence = null;
        sequence?.Kill();
        RestorePose();
    }

    private void RestorePose()
    {
        if (_playing && motionRoot != null)
        {
            motionRoot.localPosition = _restPosition;
            if (bounceHeight > 0f)
            {
                motionRoot.localRotation = _restRotation;
                motionRoot.localScale = _restScale;
            }
        }
        _playing = false;
    }
}
