using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public static PlayerAction CurrentPlayerAction;
    private void Awake()
    {
        CurrentPlayerAction = new PlayerAction();
    }

    /// <summary>
    /// Map Buttoms to unity event actions
    /// </summary>
    private void OnEnable()
    {
        // P1 Actions
        CurrentPlayerAction.P1.B1.performed += ctx => PlaneManager.Instance.ProcessInput(0, 1);
        CurrentPlayerAction.P1.B2.performed += ctx => PlaneManager.Instance.ProcessInput(0, 2);
        CurrentPlayerAction.P1.B3.performed += ctx => PlaneManager.Instance.ProcessInput(0, 3);
        CurrentPlayerAction.P1.B4.performed += ctx => PlaneManager.Instance.ProcessInput(0, 4);
        CurrentPlayerAction.P1.B5.started += ctx => PlaneManager.Instance.ProcessInput(0, 5);

        // P2 Actions
        CurrentPlayerAction.P2.B1.performed += ctx => PlaneManager.Instance.ProcessInput(1, 1);
        CurrentPlayerAction.P2.B2.performed += ctx => PlaneManager.Instance.ProcessInput(1, 2);
        CurrentPlayerAction.P2.B3.performed += ctx => PlaneManager.Instance.ProcessInput(1, 3);
        CurrentPlayerAction.P2.B4.performed += ctx => PlaneManager.Instance.ProcessInput(1, 4);
        CurrentPlayerAction.P2.B5.started += ctx => PlaneManager.Instance.ProcessInput(1, 5);

        CurrentPlayerAction.P1.Enable();
        CurrentPlayerAction.P2.Enable();
    }

    private void OnDisable()
    {
        if (CurrentPlayerAction != null)
        {
            // P1 Actions
            CurrentPlayerAction.P1.B1.performed -= ctx => PlaneManager.Instance.ProcessInput(0, 1);
            CurrentPlayerAction.P1.B2.performed -= ctx => PlaneManager.Instance.ProcessInput(0, 2);
            CurrentPlayerAction.P1.B3.performed -= ctx => PlaneManager.Instance.ProcessInput(0, 3);
            CurrentPlayerAction.P1.B4.performed -= ctx => PlaneManager.Instance.ProcessInput(0, 4);
            CurrentPlayerAction.P1.B5.started -= ctx => PlaneManager.Instance.ProcessInput(0, 5);

            // P2 Actions
            CurrentPlayerAction.P2.B1.performed -= ctx => PlaneManager.Instance.ProcessInput(1, 1);
            CurrentPlayerAction.P2.B2.performed -= ctx => PlaneManager.Instance.ProcessInput(1, 2);
            CurrentPlayerAction.P2.B3.performed -= ctx => PlaneManager.Instance.ProcessInput(1, 3);
            CurrentPlayerAction.P2.B4.performed -= ctx => PlaneManager.Instance.ProcessInput(1, 4);
            CurrentPlayerAction.P2.B5.started -= ctx => PlaneManager.Instance.ProcessInput(1, 5);

            CurrentPlayerAction.P1.Disable();
            CurrentPlayerAction.P2.Disable();
        }
    }
}
