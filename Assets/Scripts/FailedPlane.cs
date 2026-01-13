using UnityEngine;
using Cysharp.Threading.Tasks;
using System;

public class FailedPlane : MonoBehaviour
{
    [Tooltip("The blend shape index for the failure animation")]
    [SerializeField] private int FailureBlendShapeIndex;

    [SerializeField] private float BlendSpeed = 3f;
    [SerializeField] private float HoldDuration = 0.3f;

    private SkinnedMeshRenderer CurrentRenderer;

    private void Awake()
    {
        CurrentRenderer = GetComponent<SkinnedMeshRenderer>();
    }

    /// <summary>
    /// Play the failure/ invalid sequence animation
    /// </summary>
    public async UniTask Play()
    {
        float progress = 0f;
        CurrentRenderer.SetBlendShapeWeight(FailureBlendShapeIndex, 0);

        while (progress < 1f)
        {
            progress += Time.deltaTime * BlendSpeed;
            CurrentRenderer.SetBlendShapeWeight(FailureBlendShapeIndex, Mathf.Lerp(0f, 100f, progress));
            await UniTask.Yield();
        }

        CurrentRenderer.SetBlendShapeWeight(FailureBlendShapeIndex, 100f);

        // Wait for the hold duration if needed
        await UniTask.Delay(TimeSpan.FromSeconds(HoldDuration));
    }
}
