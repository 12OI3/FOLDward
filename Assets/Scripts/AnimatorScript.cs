using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Xml.Linq;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

[System.Serializable]
public class AnimationStep
{
    // Hold one or more blend shape indices
    [SerializeField] public int[] BlendShapeIndices;
}


public class AnimatorScript : MonoBehaviour
{
    [Header("Animator for Folding Animation")]
    //Trigger Sequence for the specfic sequence that
    //triggers the animation
    [SerializeField]
    public string TriggerSequence;

    //Mapping step to corresponding BlendShapes weight index
    [SerializeField]
    private AnimationStep[] CommandSequence;

    //Speed to play the animation
    [SerializeField]
    public float BlendSpeed = 3f;

    [SerializeField] public GameObject PaperPrefab;
    private SkinnedMeshRenderer CurrentRenderer;
    private CancellationTokenSource ActiveAnimation;

    //Keep track of the last BlendShape index
    private int LastPlayedIndex = -1;

    //Type of Airplane
    public int SuccessType = 0;

    private CancellationTokenSource FoldingTime = new CancellationTokenSource();

    //Animation for Robotic Arms
    [Header("Robot Arm Integration")]
    // To be assigned by PlaneManager
    public RobotArmManager armsController;

    private Queue<(AnimationStep paper, FollowPointStep arm)> animationQueue = new Queue<(AnimationStep, FollowPointStep)>();
    [Tooltip("The sequence of arm movements. Should match the CommandSequence size.")]
    [SerializeField] private FollowPointStep[] ArmCommandSequence;

    // insturctional visual effect for the step 5 prefab
    [SerializeField] private GameObject VFXStep5;
    private GameObject spawnedVFX;
    private Boolean playVFX;

    private Renderer[] AllRenderer;



    private void Awake()
    {
        CurrentRenderer = PaperPrefab.GetComponent<SkinnedMeshRenderer>();
        AllRenderer = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        ActiveAnimation = new CancellationTokenSource();

    }
    void Start()
    {
        AnimationQueue(FoldingTime.Token).Forget();
        playVFX = false;
    }
    private void OnDestroy()
    {
        FoldingTime.Cancel();
        FoldingTime.Dispose();
    }


    void Update()
    {
    }

    /// <summary>
    /// Play the Skinned Mesh animation by matching the command sequence with the index
    /// of Blendshapesweight
    /// </summary>
    /// <param name="_stepIndex"></param>
    public void PlayAnimation(int _stepIndex)
    {
        //Check for invalide step and sequence
        if (_stepIndex < 0 || _stepIndex >= CommandSequence.Length)
        {
            return;
        }

        // Placeholder for folding step
        if (_stepIndex == CommandSequence.Length - 1)
        {
            PlayExistAnimation().Forget();
            return;
        }

        if (_stepIndex == CommandSequence.Length - 2)
        {
            playVFX = true;
        }

        AnimationStep step = CommandSequence[_stepIndex];
        FollowPointStep armStep = (_stepIndex < ArmCommandSequence.Length) ? ArmCommandSequence[_stepIndex] : null;

        animationQueue.Enqueue((step, armStep));
    }

    private async UniTaskVoid PlayExistAnimation() {
        if (spawnedVFX == null) return;
        Animator animator = spawnedVFX.GetComponent<Animator>();
        if (animator == null)
        {
            Destroy(spawnedVFX);
            return;
        }
        //Trigger done animation
        animator.SetTrigger("Done");

        await UniTask.Yield(PlayerLoopTiming.Update);

        if (animator == null)
        {
            return;
        }

        // Get the length of the currently playing animation state.
        float animationLength = animator.GetCurrentAnimatorStateInfo(0).length;

        await UniTask.Delay(System.TimeSpan.FromSeconds(animationLength));
        if (spawnedVFX != null)
        {
            Destroy(spawnedVFX);
        }

    }

    /// <summary>
    /// Set an animation queue that is a single task to proceed animations
    /// </summary>
    /// <param name="token"></param>
    /// <returns></returns>
    private async UniTaskVoid AnimationQueue(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            if (animationQueue.Count > 0)
            {

                var (paperStep, armFollowStep) = animationQueue.Dequeue();

                if (armFollowStep != null && armsController != null)
                {
                    // Create a token that links the arm's task to the paper's task
                    var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                    armsController.FollowPointOnMesh(armFollowStep, CurrentRenderer, linkedCts.Token).Forget();

                    // Await the paper folding animation.
                    await PlayAnimationSequence(paperStep, token);

                    if (playVFX == true) {
                        if (VFXStep5 == null) return;
                        // assume animation on prefab is set to play on loop on awake
                        spawnedVFX = Instantiate(VFXStep5, transform);
                        playVFX = false;
                    }

                    // Once the paper is done, cancel the follow task, which triggers the "return to rest" animation.
                    linkedCts.Cancel();
                    linkedCts.Dispose();
                }
                else
                {
                    // If no arm animation, just play the paper fold.
                    await PlayAnimationSequence(paperStep, token);
                }
            }
            else
            {
                // If the queue is empty, wait for the next frame.
                await UniTask.Yield(token);
            }
        }
    }

    /// <summary>
    /// Play animations in the given sequence
    /// </summary>
    /// <param name="_step"></param>
    /// <param name="_token"></param>
    /// <returns></returns>
    private async UniTask PlayAnimationSequence(AnimationStep _step, CancellationToken _token)
    {
        // Loop through each blend shape defined for this step
        foreach (int toIndex in _step.BlendShapeIndices)
        {
            if (_token.IsCancellationRequested) return;

            // Animate from the last shape to the new one
            await DoublePlay(toIndex, LastPlayedIndex, _token);

            // The new shape is now the "last played" one for the next iteration
            LastPlayedIndex = toIndex;
        }
    }

    /// <summary>
    /// Playe the BlendShapes animation
    /// When the current BlendShapes weight is played from 0f-100f, if there is a 
    /// previous step, the previous BlendShapes weight is played form 100f-0f
    /// </summary>
    /// <param name="_toIndex"></param>
    /// _toIndex is the curent step that is being played
    /// <param name="_fromIndex"></param>
    /// _fromIndex is the recorded previous step of animation
    /// if _fromInde is -1, there is no previous step in animation sequence
    /// <returns></returns>
    private async UniTask DoublePlay(int _toIndex, int _fromIndex, CancellationToken _token)
    {
        float progress = 0f;
        while (progress < 1f)
        {
            if (_token.IsCancellationRequested)
            {
                if (_fromIndex != -1) CurrentRenderer.SetBlendShapeWeight(_fromIndex, 0f);
                if (_toIndex != -1) CurrentRenderer.SetBlendShapeWeight(_toIndex, 100f);
                return;
            }

            progress += Time.deltaTime * BlendSpeed;
            if (_fromIndex != -1) CurrentRenderer.SetBlendShapeWeight(_fromIndex, Mathf.Lerp(100f, 0f, progress));
            if (_toIndex != -1) CurrentRenderer.SetBlendShapeWeight(_toIndex, Mathf.Lerp(0f, 100f, progress));

            await UniTask.Yield(PlayerLoopTiming.Update, _token);
        }

        // Ensure final state is set
        if (_fromIndex != -1) CurrentRenderer.SetBlendShapeWeight(_fromIndex, 0f);
        if (_toIndex != -1) CurrentRenderer.SetBlendShapeWeight(_toIndex, 100f);
    }

    /// <summary>
    /// Visually reset the animation being played without destorying the game object
    /// </summary>
    public void ResetMesh()
    {

        if (CurrentRenderer != null && CurrentRenderer.sharedMesh != null)
        {
            for (int i = 0; i < CurrentRenderer.sharedMesh.blendShapeCount; i++)
            {
                CurrentRenderer.SetBlendShapeWeight(i, 0f);
            }
        }
        LastPlayedIndex = -1;
    }

    public void SetVisibility(bool isVisible)
    {
        if (AllRenderer == null)
        {
            return;
        }
        foreach (var renderer in AllRenderer)
        {
            renderer.enabled = isVisible;
        }
    }

}