
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Wave
{

    [SerializeField] private int WaveID;
    [SerializeField] private WaveSO WaveSO;
    [SerializeField] private bool IsStartWave;
    [SerializeField] private float Result;
    [SerializeField] private float Timer;
    [SerializeField] private float EndTime;
    [SerializeField] private List<Balloon> Balloons;
    [SerializeField] private List<BalloonPreset> BalloonPresets;

    public const string WAVE_TEXT = "<color=#C9E43D>WAVE </color>";

    public Wave(WaveSO _data)
    {

        this.WaveID = _data.WaveID;
        this.WaveSO = _data;
        this.IsStartWave = false;
        this.Result = 0;
        this.Timer = 0f;
        this.EndTime = _data.Time;
        this.BalloonPresets = _data.BalloonPresets;
        this.Balloons = new();
    }

    public async Task<bool> WaveFlow()
    {

        this.InitailizeWave();
        LevelManager.Instance.WaveText.text = WAVE_TEXT + this.WaveID;
        async UniTask ShowWaveText()
        {
            await UniTask.Delay(500);
            LevelManager.Instance.WaveText.enabled = true;
            await UniTask.Delay(2000);
        }
        await UniTask.WhenAll(this.CreateBalloons(), ShowWaveText());
        LevelManager.Instance.WaveText.enabled = false;

        this.IsStartWave = true;

        while (this.Result == 0)
        {

            if (!Application.isPlaying)
                return false;

            this.UpdateBalloon();
            this.UpdateTimer();
            await Task.Yield();
        }

        if (this.Result == 1)
        {
            
            LevelManager.Instance.ClearText.enabled = true;
            LevelManager.Instance.ClearSubText.enabled = true;
            await UniTask.Delay(2000);
            LevelManager.Instance.ClearText.enabled = false;
            LevelManager.Instance.ClearSubText.enabled = false;
            await UniTask.Delay(500);
        }

        LevelManager.Instance.ResetMultiplier();

        Debug.Log($"End Wave {this.WaveID} with result {this.Result}");
        return this.Result == 1;
    }

    private void InitailizeWave()
    {

        this.ResetTimer();

        LevelManager.Instance.ClearText.text = this.WaveSO.ClearText;
        LevelManager.Instance.ClearSubText.text = this.WaveSO.ClearSubText;

        if (this.WaveID == 1) {
            SoundManager.instance.StartInGameMusic();
        }
        if (this.WaveID >= 1)
        {
            LevelManager.Instance.InstructionP1B.SetActive(true);
            LevelManager.Instance.InstructionP2B.SetActive(true);
        }
        if(this.WaveID >= 3)
        {
            LevelManager.Instance.InstructionP1A.SetActive(true);
            LevelManager.Instance.InstructionP2C.SetActive(true);
        }
        if(this.WaveID == 7)
        {

            SoundManager.instance.StartIntenseMusic();
        }
    }

    private async UniTask CreateBalloons()
    {

        this.Balloons = new();
        foreach (BalloonPreset preset in this.BalloonPresets)
        {

            GameObject ob = Object.Instantiate(LevelManager.Instance.BalloonPrefab, LevelManager.Instance.BalloonParent);
            Balloon balloon = ob.GetComponent<Balloon>();
            await balloon.InitializeBalloon(this.Balloons.Count, preset, this);
            this.Balloons.Add(balloon);
        }
    }

    public void UpdateBalloon()
    {

        foreach (Balloon balloon in this.Balloons)
        {
            balloon.UpdateBalloon();
        }
    }

    public void PopBalloon(int _id)
    {

        int index = -1;
        for (int i = 0; i < this.Balloons.Count; i++)
        {

            if (this.Balloons[i].GetBalloonID() == _id)
            {

                index = i;
            }
        }

        if (index != -1)
        {

            Balloon balloon = this.Balloons[index];
            this.Balloons.RemoveAt(index);
            GameObject.Destroy(balloon.gameObject);
            _ = GameManager.Instance.CameraShake();
            SoundManager.instance.PlaySFX(SoundManager.SfxClip.BalloonExplosion);
        }

        if (this.Balloons.Count == 0 && this.Result == 0)
        {
            this.Result = 1;
        }
    }

    public (bool, int, Vector3) GettingAttack(AttackData _data, int _delay = 0)
    {

        if (!this.IsStartWave)
            return (false, 0, Vector3.zero);

        int point = 0;
        Vector3 pos = Vector3.zero;
        Balloon target = null;

        if (this.IsStartWave)
        {

            (bool isAttackable, BalloonType type, int blocks, int distance) best = (false, BalloonType.None, 0, int.MaxValue);
            foreach (Balloon balloon in this.Balloons)
            {

                (bool isAttackable, BalloonType type, int blocks, int distance) data = balloon.GetPriorityData(_data);

                if (!data.isAttackable)
                    continue;

                if (target == null)
                {
                    best = data;
                    target = balloon;
                    continue;
                }

                if (data.type > best.type)
                {
                    best = data;
                    target = balloon;
                    continue;
                }
                else if (data.type < best.type)
                    continue;
                if (data.blocks > best.blocks)
                {
                    best = data;
                    target = balloon;
                    continue;
                }
                else if (data.blocks < best.blocks)
                    continue;

                if (data.distance < best.distance)
                {
                    best = data;
                    target = balloon;
                    continue;
                }
                else if (data.distance > best.distance)
                    continue;
            }

            if (target != null)
            {
                
                pos = target.transform.position;
                if(target.TryPopBalloon(_data))
                {

                    point = target.GetBalloonScore();
                    async UniTask DelayPop()
                    {
                        await UniTask.Delay(_delay);
                        this.PopBalloon(target.GetBalloonID());
                    }
                    _ = DelayPop();
                }
            }
        }

        return (target != null, point, pos);
    }

    private void ResetTimer()
    {

        this.Timer = 0;
        LevelManager.Instance.TimerText.color = Color.white;
        LevelManager.Instance.TimerText.fontSize = 72;
        if (this.EndTime == -1f)
        {
            LevelManager.Instance.TimerText.text = "-";
        }
        else
        {
            LevelManager.Instance.TimerText.text = this.EndTime.ToString("F2");
        }
    }

    private void UpdateTimer()
    {

        if (this.Result != 0) return;
        if (this.EndTime == -1f)
        {
            LevelManager.Instance.TimerText.text = "-";
            return;
        }

        this.Timer += Time.deltaTime;
        if (this.Timer >= this.EndTime)
        {
            this.Timer = this.EndTime;
            this.Result = -1;
        }
        else if (this.Timer >= this.EndTime - 10f)
        {

            LevelManager.Instance.TimerText.color = Color.red;
            LevelManager.Instance.TimerText.fontSize = 80;
        }

        LevelManager.Instance.TimerText.text = (this.EndTime - this.Timer).ToString("F2");
    }

    public List<Balloon> GetBalloons() => this.Balloons;
}