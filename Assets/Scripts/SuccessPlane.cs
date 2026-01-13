using UnityEngine;
using Cysharp.Threading.Tasks;
using System;

public class SuccessPlane : MonoBehaviour
{
    [Tooltip("The blend shape index for the success animation")]
    [SerializeField] private int[] SuccessBlendShapeIndex;

    [SerializeField] private const float BLEND_SPEED = 4f;
    [SerializeField] private const float HOLD_DURATION = 2f;
    [SerializeField] private const float SHOOT_DISTANCE = 1000f;

    public float speed = 30f;
    public float rotationSpeed = 10f;

    private SkinnedMeshRenderer CurrentRenderer;
    private Vector3 OriginalPosition;
    public GameObject PaperPrefab;
    public GameObject vfxHit;

    private void Awake()
    {
        CurrentRenderer = PaperPrefab.GetComponent<SkinnedMeshRenderer>();
        this.OriginalPosition = PaperPrefab.transform.position;
    }

    /// <summary>
    /// Play the success animation based on the given index
    /// </summary>
    /// <returns></returns>
    public async UniTask Play(AttackData _data)
    {
        // Reset blend shapes
        for (int i = 0; i < SuccessBlendShapeIndex.Length; i++)
        {
            CurrentRenderer.SetBlendShapeWeight(SuccessBlendShapeIndex[i], 0);
        }
        CurrentRenderer.SetBlendShapeWeight(SuccessBlendShapeIndex[0], 100f);

        // Animate through the sequence
        for (int i = 1; i < SuccessBlendShapeIndex.Length; i++)
        {
            float progress = 0f;
            while (progress < 1f)
            {
                progress += Time.deltaTime * BLEND_SPEED;
                CurrentRenderer.SetBlendShapeWeight(SuccessBlendShapeIndex[i], Mathf.Lerp(0f, 100f, progress));
                CurrentRenderer.SetBlendShapeWeight(SuccessBlendShapeIndex[i - 1], Mathf.Lerp(100f, 0f, progress));
                await UniTask.Yield();
            }
        }

        SoundManager.instance.PlaySFX(SoundManager.SfxClip.PlaneLaunch);
        // Await the shoot animation and destory of the gameobject
        await this.Shoot(_data);
    }

    /// <summary>
    /// Called automatically after the blend animation.
    /// </summary>
    private async UniTask Shoot(AttackData _data)
    {
        (bool isSuucess ,Vector3 targetPosition) = LevelManager.Instance.LaunchAttack(_data);
        Debug.Log(isSuucess);

        if (isSuucess)
        {
            while (Vector3.Distance(PaperPrefab.transform.position, targetPosition) > 1.0f && targetPosition != null)
            {
                Vector3 directionToTarget = (targetPosition - PaperPrefab.transform.position).normalized;
                PaperPrefab.transform.LookAt(targetPosition);
                PaperPrefab.transform.Rotate(90, 0, 0);
                PaperPrefab.transform.position += directionToTarget * speed * Time.deltaTime;
                await UniTask.Yield();
            }

            if (vfxHit != null)
            {
                Instantiate(vfxHit, PaperPrefab.transform.position, Quaternion.identity);
            }
        }
        else
        {
            float elapsedTime = 0f;
            float initialLaunchDuration = 0.13f;

            while (elapsedTime < initialLaunchDuration)
            {
                PaperPrefab.transform.position += PaperPrefab.transform.up * speed * Time.deltaTime;

                elapsedTime += Time.deltaTime;
                await UniTask.Yield(); // Wait for the next frame
            }
            while (elapsedTime < 1f)
            {
                Vector3 directionToTarget = (new Vector3(0, PaperPrefab.transform.position.y + 20, 0) - PaperPrefab.transform.position).normalized;

                PaperPrefab.transform.position += -directionToTarget * speed * Time.deltaTime;
                elapsedTime += Time.deltaTime;
                await UniTask.Yield();
            }
                
        }

    }

}
