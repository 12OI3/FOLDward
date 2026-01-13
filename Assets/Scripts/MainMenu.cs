using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public class MainMenu : MonoBehaviour
{

    private int JumpLevel;
    private CancellationTokenSource CTS;
    private PlayerAction CurrentPlayerAction;
    private bool IsActive;
    [SerializeField] private bool IsPlayer1Ready;
    [SerializeField] private bool IsPlayer2Ready;
    
    public TextMeshProUGUI StartText;
    public List<string> StartMessages = new (){
        "Press space to <color=#C9E43D>START</color>",
        "One player is <color=#C9E43D>ready</color>.",
        "Two players on board, <color=#C9E43D>FOLDward</color>."};

    void Start()
    {
        _ = this.MenuFlow();
    }

    void Update()
    {

        if (this.CTS != null)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                this.JumpLevel = 1;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                this.JumpLevel = 2;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                this.JumpLevel = 3;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                this.JumpLevel = 4;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha5))
            {
                this.JumpLevel = 5;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha6))
            {
                this.JumpLevel = 6;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha7))
            {
                this.JumpLevel = 7;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha8))
            {
                this.JumpLevel = 8;
                this.CTS?.Cancel();
            }
            else if (Input.GetKeyDown(KeyCode.Alpha9))
            {
                this.JumpLevel = 9;
                this.CTS?.Cancel();
            }
        }
    }

    public async Task MenuFlow()
    {

        this.IsActive = true;
        this.IsPlayer1Ready = false;
        this.IsPlayer2Ready = false;

        this.JumpLevel = 0;
        Animation animation = this.GetComponent<Animation>();
        animation.clip = animation.GetClip("MainMenuEnter");
        animation.Play();
        while (animation.isPlaying)
        {
            await UniTask.NextFrame();
        }

        this.EnableMainMenuPlayerControl();

        this.CTS = new();
        animation.clip = animation.GetClip("MainMenuIdle");
        while (!this.CTS.Token.IsCancellationRequested)
        {

            await UniTask.NextFrame();
            animation.Play();
            while (animation.isPlaying && !this.CTS.Token.IsCancellationRequested)
            {
                await UniTask.NextFrame();
            }
            animation.Stop();
        }

        this.DisableMainMenuPlayerControl();

        animation.clip = animation.GetClip("MainMenuExit");
        animation.Play();
        while (animation.isPlaying)
        {
            await UniTask.NextFrame();
        }
        this.CTS.Dispose();
        this.CTS = null;
        await UniTask.Delay(200);
        this.IsActive = false;
        SoundManager.instance.StartInGameMusic();

        _ = GameManager.Instance.RunLevel(this.JumpLevel);
    }

    public void PlayerPressStart(int _playerID, int _buttonID)
    {
        if (!this.IsActive) return;
        if (_buttonID != 5) return;

        if (_playerID == 0)
        {
            this.IsPlayer1Ready = !this.IsPlayer1Ready;
            SoundManager.instance.PlaySFX(this.IsPlayer1Ready ? SoundManager.SfxClip.CorrectButtonPress : SoundManager.SfxClip.ThrowTrashAway);
        }
        if (_playerID == 1)
        {
            this.IsPlayer2Ready = !this.IsPlayer2Ready;
            SoundManager.instance.PlaySFX(this.IsPlayer2Ready ? SoundManager.SfxClip.CorrectButtonPress : SoundManager.SfxClip.ThrowTrashAway);
        }

        if(this.IsPlayer1Ready && this.IsPlayer2Ready)
        {
            this.JumpLevel = 0;
            this.CTS?.Cancel();
            this.StartText.text = this.StartMessages[2];
        }
        else if (this.IsPlayer1Ready || this.IsPlayer2Ready)
        {
            this.StartText.text = this.StartMessages[1];
        }
        else
        {
            this.StartText.text = this.StartMessages[0];
        }
    }
    
    private void EnableMainMenuPlayerControl()
    {

        this.CurrentPlayerAction = new PlayerAction();

        CurrentPlayerAction.P1.B5.started += ctx => this.PlayerPressStart(0, 5);
        CurrentPlayerAction.P2.B5.started += ctx => this.PlayerPressStart(1, 5);

        CurrentPlayerAction.P1.Enable();
        CurrentPlayerAction.P2.Enable();
    }

    private void DisableMainMenuPlayerControl()
    {
        if (CurrentPlayerAction != null)
        {
            CurrentPlayerAction.P1.B5.started -= ctx => this.PlayerPressStart(0, 5);
            CurrentPlayerAction.P2.B5.started -= ctx => this.PlayerPressStart(1, 5);

            CurrentPlayerAction.P1.Disable();
            CurrentPlayerAction.P2.Disable();

            this.CurrentPlayerAction = null;
        }
    }
}
