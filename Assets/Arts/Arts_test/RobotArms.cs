using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class RobotArms : MonoBehaviour
{
    //only for test
    [SerializeField] private float testDuration = 1f;
    [SerializeField] private float testArcHeight = 7f;
    [SerializeField] private float testQuitRatio = 0.9f;
    [SerializeField] private bool testStartLeft = true;

    //[SerializeField] private bool testStartHold = false;
    [SerializeField] private bool testEndHold = false;

    [SerializeField] private Vector3 testIniPos;
    [SerializeField] private Vector3 testIniRot;
    [SerializeField] private Vector3 testEndPos;
    [SerializeField] private Vector3 testEndRot;
    
    //real properties
    [SerializeField] private Transform leftTarget;
    [SerializeField] private Transform rightTarget;
    [SerializeField] private Animator leftAnimator;
    [SerializeField] private Animator rightAnimator;
    //[SerializeField] private Vector3 OriginalPos;
    //[SerializeField] private Vector3 OriginalRot;
    
    void Start()
    {
        StartCoroutine(Fold(testStartLeft, testIniPos, testIniRot, testEndPos, testEndRot, testDuration, testArcHeight, testQuitRatio, testEndHold));
    }
    
    void Update()
    {
        
    }

    public IEnumerator Fold(bool startLeft, 
        Vector3 iniPos, Vector3 iniRot, 
        Vector3 endPos, Vector3 endRot, 
        float duration, float arcHeight, 
        float quitRatio, 
         bool endHold = false, bool startHold = false,
        float handAnimDuration = 1.0f)
    {
        float timer = 0.0f;
        float t = 0f;

        //位置插值（用二次贝塞尔曲线形成弧线）
        Vector3 control = (iniPos + endPos) * 0.5f; 
        control.y += arcHeight; 
        
        Transform target = startLeft ? leftTarget : rightTarget;
        Animator animator = startLeft ? leftAnimator : rightAnimator;
        
        if (startHold)
        {
            animator.SetBool("Hold", true);
        }
        else
        {
            animator.SetBool("Hold", false);
        }

        while (t <= quitRatio)
        {
            t = Mathf.Clamp01(timer / duration);
            timer += Time.deltaTime * 1;
            Vector3 pos = Mathf.Pow(1 - t, 2) * iniPos
                          + 2 * (1 - t) * t * control
                          + Mathf.Pow(t, 2) * endPos;

            //旋转插值
            Quaternion rot = Quaternion.Slerp(Quaternion.Euler(iniRot), Quaternion.Euler(endRot), t / quitRatio);

            //应用到 target
            target.position = pos;
            target.rotation = rot;
            
            if (t >= (duration * quitRatio - handAnimDuration) / duration * quitRatio)
            {
                if (endHold)
                {
                    animator.SetBool("Hold", true);
                }
                else
                {
                    animator.SetBool("Hold", false);
                }
            }
            
            yield return null;
        }
    }
}
