using UnityEngine;
using Cysharp.Threading.Tasks;
using System.Threading;

[System.Serializable]
public class FollowPointStep
{
    [Tooltip("Check this to use the both arms.")]
    public bool bothArms = false;
    
    //[Tooltip("Check this if want to set the other hand to rest pos in the beginning")]
    //public bool startResetTheOther = false;
    
    [Tooltip("Check this to use the left arm.")]
    public bool useLeftArm = true;

    [Tooltip("VertexIndexFinder to follow on paper")]
    public int vertexIndexToFollow;

    [Tooltip("offset for the hand to not clip through paper")]
    public Vector3 followOffset = Vector3.zero;

    [Header("Approach Settings")]
    // snapping on to the point or smoothly move toward it
    public bool smoothApproach = true;
    public float approachDuration = 0.2f;
    public float arcHeight = 0f;

    [Header("Return Settings")]
    [Tooltip("Should the arm return to its rest position after this step is complete?")]
    public bool returnToRestAfter = true;
    [Tooltip("How long it takes for the arm to return (if enabled).")]
    public float returnDuration = 0.3f;

    public float quitRatio = 1f;

    [Header("Rotation Settings")]
    public Vector3 startRotation;
    public Vector3 endRotation;

    [Header("Hand Animation")]
    [Tooltip("Should the arm start and/or end in holding states?")]
    public bool startHolding;
    public bool endHolding;

}


public class RobotArmManager : MonoBehaviour
{

    [Header("IK Targets")]
    [SerializeField] private Transform leftArmTarget;
    [SerializeField] private Transform rightArmTarget;

    [Header("Rest Positions")]
    [Tooltip("The local position where the left arm's target should return.")]
    [SerializeField] private Vector3 leftArmRestPosition;
    [Tooltip("The local position where the right arm's target should return.")]
    [SerializeField] private Vector3 rightArmRestPosition;

    [Header("Animator")]
    [SerializeField] private Animator leftArmAnimator;
    [SerializeField] private Animator rightArmAnimator;
    // local rotation for the Arms when at rest state
    [SerializeField] private Vector3 ArmRestRotationLeft;
    [SerializeField] private Vector3 ArmRestRotationRight;

    private Mesh bakedMesh;

    private void Awake()
    {
        bakedMesh = new Mesh(); 
    }
    private void Start()
    {
    }

    /// <summary>
    /// Determine use left or right arm and follow the vertex on mesh via bezier curve
    /// </summary>
    /// <param name="step"></param>
    /// <param name="paperMeshRenderer"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    public async UniTask FollowPointOnMesh(FollowPointStep step, 
        SkinnedMeshRenderer paperMeshRenderer, CancellationToken token)
    {
        if (!step.bothArms)
        {
            Animator animator = step.useLeftArm ? leftArmAnimator : rightArmAnimator;
            Transform target = step.useLeftArm ? leftArmTarget : rightArmTarget;
            /*
            Transform targetRest;
            Quaternion startRotationRest = Quaternion.identity;
            Vector3 startPositionRest = Vector3.zero;
            */
            
            Transform paperTransform = paperMeshRenderer.transform;

            if (animator != null) { 
                animator.SetBool("Hold", step.startHolding); 
            }

            /*
            if (step.startResetTheOther)
            {
                Animator animatorRest = step.useLeftArm ? rightArmAnimator : leftArmAnimator;
                targetRest = step.useLeftArm ? rightArmTarget : leftArmTarget;
                startPositionRest = targetRest.position;
                startRotationRest = targetRest.localRotation;
                if (animatorRest != null) animator.SetBool("Hold", false);
            }
            */

            if (step.smoothApproach && step.approachDuration > 0)
            {
                Vector3 startPos = target.position;
                Quaternion startRot = target.localRotation;
                float timer = 0f;
                while (timer < step.approachDuration)
                {
                    if (paperMeshRenderer == null || target == null)
                    {
                        return;
                    }
                    if (token.IsCancellationRequested) return;
                    timer += Time.deltaTime;
                    float t = Mathf.Clamp01(timer / step.approachDuration);

                    paperMeshRenderer.BakeMesh(bakedMesh);
                    Vector3 endPos = paperTransform.TransformPoint(bakedMesh.vertices[step.vertexIndexToFollow]) + step.followOffset;

                    // Bezier curve 
                    Vector3 controlPoint = (startPos + endPos) * 0.5f;
                    controlPoint.y += step.arcHeight; 

                    target.position = Vector3.Lerp(Vector3.Lerp(startPos, controlPoint, t), Vector3.Lerp(controlPoint, endPos, t), t);

                    // Rotation logic
                    Quaternion initialRot = Quaternion.Euler(step.startRotation);
                    Quaternion finalRot = Quaternion.Euler(step.endRotation);
                    target.localRotation = Quaternion.Slerp(Quaternion.Slerp(startRot, initialRot, t), finalRot, t);
                    
                    /*
                    if (step.startResetTheOther)
                    {
                        Vector3 endPosRest = step.useLeftArm ? rightArmRestPosition : leftArmRestPosition;

                        // Bezier curve 
                        Vector3 controlPointRest = (startPositionRest + endPosRest) * 0.5f;
                        controlPoint.y += step.arcHeight; 

                        target.position = Vector3.Lerp(Vector3.Lerp(startPositionRest, controlPointRest, t), Vector3.Lerp(controlPointRest, endPosRest, t), t);

                        // Rotation logic
                        Quaternion endRotRest = Quaternion.Euler(step.useLeftArm ? ArmRestRotationRight : ArmRestRotationLeft);
                        target.localRotation = Quaternion.Slerp(startRotationRest, endRotRest, t);
                    }
                    */

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
            }

            // snap to certain position
            while (!token.IsCancellationRequested)
            {
                if (paperMeshRenderer == null || target == null)
                {
                    return;
                }
                paperMeshRenderer.BakeMesh(bakedMesh);
                if (step.vertexIndexToFollow < bakedMesh.vertices.Length)
                {
                    Vector3 worldVertexPos = paperTransform.TransformPoint(bakedMesh.vertices[step.vertexIndexToFollow]);
                    target.position = worldVertexPos + step.followOffset;

                    target.localRotation = Quaternion.Euler(step.endRotation);
                }
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            // return to resting position when animation is finished
            if (step.returnToRestAfter)
            {
                Vector3 restPos = step.useLeftArm ? leftArmRestPosition : rightArmRestPosition;
                Vector3 startReturnPos = transform.InverseTransformPoint(target.position);
                Quaternion startReturnRot = target.localRotation;
                float timer = 0f;
                float t = 0f;

                // Loop to check against the quitRatio
                while (t < step.quitRatio)
                {
                    if (target == null)
                    {
                        break;
                    }

                    timer += Time.deltaTime;
                    t = Mathf.Clamp01(timer / step.returnDuration);

                    // Bezier curve calculation for the arc
                    Vector3 controlPoint = (startReturnPos + restPos) * 0.5f;
                    controlPoint.y += step.arcHeight; // Use the same arcHeight for the return trip

                    target.localPosition = Vector3.Lerp(Vector3.Lerp(startReturnPos, controlPoint, t), Vector3.Lerp(controlPoint, restPos, t), t);
                    
                    Vector3 ArmRestRotation = step.useLeftArm ? ArmRestRotationLeft : ArmRestRotationRight;
                
                    target.localRotation = Quaternion.Slerp(startReturnRot, Quaternion.Euler(ArmRestRotation), t);

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
            }
            if (animator != null) animator.SetBool("Hold", step.endHolding);
        }
        else
        {
            Animator[] animator = new Animator[] { leftArmAnimator, rightArmAnimator };
            Transform[] target = new Transform[] { leftArmTarget, rightArmTarget };
            Transform paperTransform = paperMeshRenderer.transform;

            if (animator[1] != null) { 
                animator[0].SetBool("Hold", step.startHolding); 
                animator[1].SetBool("Hold", step.startHolding); 
            }

            if (step.smoothApproach && step.approachDuration > 0)
            {
                Vector3 startPos0 = target[0].position;
                Vector3 startPos1 = target[1].position;
                Quaternion startRot0 = target[0].localRotation;
                Quaternion startRot1 = target[1].localRotation;
                float timer = 0f;
                while (timer < step.approachDuration)
                {

                    if (paperMeshRenderer == null || target[0] == null || target[1] == null)
                    {
                        return;
                    }
                    if (token.IsCancellationRequested) return;
                    timer += Time.deltaTime;
                    float t = Mathf.Clamp01(timer / step.approachDuration);

                    paperMeshRenderer.BakeMesh(bakedMesh);
                    Vector3 endPos0 = paperTransform.TransformPoint(bakedMesh.vertices[step.vertexIndexToFollow]) + step.followOffset;
                    
                    //Symmetrize
                    
                    
                    Vector3 toPos = endPos0 - transform.position;
                    Vector3 mirrored = toPos - 2 * Vector3.Dot(toPos, transform.right) * transform.right;
                    Vector3 endPos1 = transform.position + mirrored;



                    
                    // Bezier curve 
                    Vector3 controlPoint0 = (startPos0 + endPos0) * 0.5f;
                    controlPoint0.y += step.arcHeight; 
                    
                    Vector3 controlPoint1 = (startPos1 + endPos1) * 0.5f;
                    controlPoint1.y += step.arcHeight; 

                    target[0].position = Vector3.Lerp(Vector3.Lerp(startPos0, controlPoint0, t), Vector3.Lerp(controlPoint0, endPos0, t), t);
                    target[1].position = Vector3.Lerp(Vector3.Lerp(startPos1, controlPoint1, t), Vector3.Lerp(controlPoint1, endPos1, t), t);

                    // Rotation logic
                    Quaternion initialRot0 = Quaternion.Euler(step.startRotation);
                    Quaternion finalRot0 = Quaternion.Euler(step.endRotation);
                    
                    Quaternion worldRotIni = transform.rotation * initialRot0;
                    Vector3 mirroredForwardIni = Vector3.Reflect(worldRotIni * Vector3.forward, transform.right);
                    Vector3 mirroredUpIni = Vector3.Reflect(worldRotIni * Vector3.up, transform.right);
                    Quaternion mirroredWorldRotIni = Quaternion.LookRotation(mirroredForwardIni, mirroredUpIni);
                    Quaternion initialRot1 = Quaternion.Inverse(transform.rotation) * mirroredWorldRotIni;
                    
                    Quaternion worldRotFin = transform.rotation * finalRot0;
                    Vector3 mirroredForwardFin = Vector3.Reflect(worldRotFin * Vector3.forward, transform.right);
                    Vector3 mirroredUpFin = Vector3.Reflect(worldRotFin * Vector3.up, transform.right);
                    Quaternion mirroredWorldRotFin = Quaternion.LookRotation(mirroredForwardFin, mirroredUpFin);
                    Quaternion beforeFinalRot1 = Quaternion.Inverse(transform.rotation) * mirroredWorldRotFin;
                    Quaternion finalRot1 = Quaternion.Euler(new Vector3(beforeFinalRot1.eulerAngles.x, beforeFinalRot1.eulerAngles.y, -180f + beforeFinalRot1.eulerAngles.z));
                    
                    target[0].localRotation = Quaternion.Slerp(Quaternion.Slerp(startRot0, initialRot0, t), finalRot0, t);
                    target[1].localRotation = Quaternion.Slerp(Quaternion.Slerp(startRot1, initialRot1, t), finalRot1, t);

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
            }

            // snap to certain position
            while (!token.IsCancellationRequested)
            {
                if (paperMeshRenderer == null || target[0] == null || target[1] == null)
                {
                    return;
                }
                paperMeshRenderer.BakeMesh(bakedMesh);
                if (step.vertexIndexToFollow < bakedMesh.vertices.Length)
                {
                    Vector3 worldVertexPos = paperTransform.TransformPoint(bakedMesh.vertices[step.vertexIndexToFollow]);
                    target[0].position = worldVertexPos + step.followOffset;
                    
                    Vector3 toPos = target[0].position - transform.position;
                    Vector3 mirrored = toPos - 2 * Vector3.Dot(toPos, transform.right) * transform.right;
                    target[1].position = transform.position + mirrored;

                    target[0].localRotation = Quaternion.Euler(step.endRotation);
                    Quaternion worldRot = transform.rotation * Quaternion.Euler(step.endRotation);
                    Vector3 mirroredForward = Vector3.Reflect(worldRot * Vector3.forward, transform.right);
                    Vector3 mirroredUp = Vector3.Reflect(worldRot * Vector3.up, transform.right);
                    Quaternion mirroredWorldRot = Quaternion.LookRotation(mirroredForward, mirroredUp);
                    Quaternion rot1 = Quaternion.Inverse(transform.rotation) * mirroredWorldRot;
                    target[1].localRotation = Quaternion.Euler(new Vector3(rot1.eulerAngles.x, rot1.eulerAngles.y, -180f + rot1.eulerAngles.z));
                }
                await UniTask.Yield(PlayerLoopTiming.Update);
            }

            // return to resting position when animation is finished
            if (step.returnToRestAfter)
            {
                Vector3[] restPos = new Vector3[] {leftArmRestPosition, rightArmRestPosition};
                Vector3 startReturnPos0 = transform.InverseTransformPoint(target[0].position);
                Quaternion startReturnRot0 = target[0].localRotation;
                Vector3 startReturnPos1 = transform.InverseTransformPoint(target[1].position);
                Quaternion startReturnRot1 = target[1].localRotation;
                float timer = 0f;
                float t = 0f;

                // Loop to check against the quitRatio
                while (t < step.quitRatio)
                {
                    if (target[0] == null || target[1] == null)
                    {
                        break;
                    }
                    timer += Time.deltaTime;
                    t = Mathf.Clamp01(timer / step.returnDuration);

                    // Bezier curve calculation for the arc
                    Vector3 controlPoint0 = (startReturnPos0 + restPos[0]) * 0.5f;
                    Vector3 controlPoint1 = (startReturnPos1 + restPos[1]) * 0.5f;
                    controlPoint0.y += step.arcHeight; // Use the same arcHeight for the return trip
                    controlPoint1.y += step.arcHeight; // Use the same arcHeight for the return trip

                    target[0].localPosition = Vector3.Lerp(Vector3.Lerp(startReturnPos0, controlPoint0, t), Vector3.Lerp(controlPoint0, restPos[0], t), t);
                    target[1].localPosition = Vector3.Lerp(Vector3.Lerp(startReturnPos1, controlPoint0, t), Vector3.Lerp(controlPoint1, restPos[1], t), t);

                    target[0].localRotation = Quaternion.Slerp(startReturnRot0, Quaternion.Euler(ArmRestRotationLeft), t);
                    target[1].localRotation = Quaternion.Slerp(startReturnRot1, Quaternion.Euler(ArmRestRotationRight), t);

                    await UniTask.Yield(PlayerLoopTiming.Update);
                }
            }
            if (animator != null) animator[0].SetBool("Hold", step.endHolding);
            if (animator != null) animator[1].SetBool("Hold", step.endHolding);
        }
    }
}