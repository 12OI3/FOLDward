using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelManager : MonoBehaviour
{

    private const float PLAYER_SPAWN_POSITION_X = 6.6f;
    private const float PLAYER_SPAWN_POSITION_Y = -3f;
    private const float PLAYER_SPAWN_POSITION_Z = 14.3f;
    private const float PLAYER_SPAWN_ROTATION_X = 22;
    private const float PLAYER_SPAWN_ROTATION_Y = 180;
    private const float PLAYER_SPAWN_ROTATION_Z = 4;
    private const int PLAYER_AMOUNT = 2;

    [SerializeField] private int CurrentWave;
    [SerializeField] private List<Wave> Waves;
    [SerializeField] private List<WaveSO> WaveSO;

    [SerializeField] private List<Player> Players;
    [SerializeField] private GameObject PlayerPrefab; 
    [SerializeField] private Transform PlayerParent;

    [SerializeField] public GameObject InstructionP1B;
    [SerializeField] public GameObject InstructionP2B;
    [SerializeField] public GameObject InstructionP1A;
    [SerializeField] public GameObject InstructionP2C;

    public GameObject BalloonPrefab; 
    public Transform BalloonParent;

    public TextMeshProUGUI TimerText;

    public int Score;
    private int JumpLevel;
    private int CurrentScoringEffectCounter;
    public TextMeshProUGUI ScoreText;
    public GameObject GainScorePrefab;
    public GameObject PopVFXPrefab;
    public float Multiplier;
    public float MultiplierTimer;
    public TextMeshProUGUI MultiplierText;
    public RectTransform MultiplierBar;
    public const string MULTIPLIER_PREFIX = "score ";
    public const float MULTIPLIER_INIT = 1f;
    public const float MULTIPLIER_GAIN = 0.5f;
    public const float MULTIPLIER_TIME = 4f;

    public TextMeshProUGUI WaveText;
    public TextMeshProUGUI ClearText;
    public TextMeshProUGUI ClearSubText;

    void Update()
    {

        this.CheckMultiplier();

        
        if (Input.GetKeyDown(KeyCode.Z))
        {

            AttackData data = new();
            data.Player = 0;
            data.Type = 0;
            this.LaunchAttack(data);
        }
        else if (Input.GetKeyDown(KeyCode.X))
        {

            AttackData data = new();
            data.Player = 0;
            data.Type = 1;
            this.LaunchAttack(data);
        }
        else if (Input.GetKeyDown(KeyCode.C))
        {

            AttackData data = new();
            data.Player = 0;
            data.Type = 2;
            this.LaunchAttack(data);
        }
        else if (Input.GetKeyDown(KeyCode.B))
        {

            AttackData data = new();
            data.Player = 1;
            data.Type = 0;
            this.LaunchAttack(data);
        }
        else if (Input.GetKeyDown(KeyCode.N))
        {

            AttackData data = new();
            data.Player = 1;
            data.Type = 1;
            this.LaunchAttack(data);
        }
        else if (Input.GetKeyDown(KeyCode.M))
        {

            AttackData data = new();
            data.Player = 1;
            data.Type = 2;
            this.LaunchAttack(data);
        }
    }

    public async Task<int> LevelFlow(int _jump = 0)
    {

        Debug.Log("LevelFlow: Start initialize level");
        this.InitializeLevel();
        this.JumpLevel = _jump;
        Debug.Log("LevelFlow: Finish initialize level");

        Debug.Log("LevelFlow: Start update level");
        while (await this.UpdateLevel())
        {
            await Task.Yield();
        }
        Debug.Log("LevelFlow: Finish update level");

        Debug.Log("LevelFlow: Start end level");
        this.EndLevel();
        Debug.Log("LevelFlow: Finish end level");

        return this.Score;
    }

    #region Initailize Level

    private void InitializeLevel()
    {

        this.Score = 0;
        this.CurrentWave = 0;

        this.Players = this.CreatePlayers();
        this.Waves = this.CreateWaves();
    }

    private List<Player> CreatePlayers()
    {

        List<Player> list = new();
        for (int i = 0; i < PLAYER_AMOUNT; i++)
        {
            GameObject ob = Instantiate(this.PlayerPrefab, this.PlayerParent);
            ob.transform.SetLocalPositionAndRotation(new Vector3(i == 0 ? -PLAYER_SPAWN_POSITION_X : PLAYER_SPAWN_POSITION_X, PLAYER_SPAWN_POSITION_Y, PLAYER_SPAWN_POSITION_Z), Quaternion.Euler(PLAYER_SPAWN_ROTATION_X, PLAYER_SPAWN_ROTATION_Y, i == 0 ? PLAYER_SPAWN_ROTATION_Z : -PLAYER_SPAWN_ROTATION_Z));
            Player player = ob.GetComponent<Player>();
            player.InitializePlayer(i);
            PlaneManager.Instance.SetPlayerAsSpawnPoint(player);
            list.Add(player);
        }

        return list;
    }

    private List<Wave> CreateWaves()
    {

        List<Wave> list = new();
        foreach (WaveSO so in this.WaveSO)
        {
            Wave wave = new(so);
            list.Add(wave);
        }

        return list;
    }

    #endregion

    #region Update Level

    private async Task<bool> UpdateLevel()
    {

        bool isSuccess = true;
        if (this.JumpLevel > 0)
        {
            this.JumpLevel--;
        }
        else
        {

            isSuccess = await this.Waves[this.CurrentWave].WaveFlow();
            this.ResetMultiplier();
        }
        
        this.CurrentWave++;
        return isSuccess && this.CurrentWave < this.Waves.Count;
    }

    public (bool, Vector3) LaunchAttack(AttackData _data)
    {

        (bool isSuccess, int score, Vector3 pos) = this.Waves[this.CurrentWave].GettingAttack(_data, 0);
        this.GainScore(score, pos);
        return (isSuccess, pos);

    }

    public Transform BallonTransformPosition(AttackData _data)
    {

        (bool isSuccess, int score, Vector3 pos) = this.Waves[this.CurrentWave].GettingAttack(_data, 0);
        this.GainScore(score, pos);
        return transform;

    }

    public void GainScore(int _amount, Vector3 _pos)
    {

        if (_amount == 0)
            return;

        int gain = (int)(_amount * this.Multiplier);
        this.Score += gain;
        this.ScoreText.text = $"{this.Score}";
        this.MultiplierText.text = MULTIPLIER_PREFIX + "x" + this.GainMultiplier().ToString("F1");
        this.MultiplierText.color = GameManager.Instance.MainColor;
        async UniTask ScoringEffect()
        {

            this.CurrentScoringEffectCounter++;
            int index = this.CurrentScoringEffectCounter;

            this.ScoreText.fontSize = 72;
            this.MultiplierText.fontSize = 50;
            await UniTask.Delay(100);
            if (this.CurrentScoringEffectCounter == index)
            {

                this.ScoreText.fontSize = 80;
                this.MultiplierText.fontSize = 60;
            }
        }
        _ = ScoringEffect();

        GameObject obText = Instantiate(this.GainScorePrefab);
        obText.transform.SetLocalPositionAndRotation(_pos, Quaternion.identity);
        obText.GetComponentInChildren<TextMeshProUGUI>().text = "+" + gain;
        GameObject obVFX = Instantiate(this.PopVFXPrefab);
        obVFX.transform.SetLocalPositionAndRotation(_pos, Quaternion.identity);
        async UniTask DelayKill()
        {
            await UniTask.Delay(2000);
            Destroy(obText);
            Destroy(obVFX);
        }
        _ = DelayKill();
    }

    private float GainMultiplier()
    {
        this.MultiplierTimer = 0;
        this.MultiplierBar.localScale = new Vector2(1, 1);
        this.Multiplier += MULTIPLIER_GAIN;
        return this.Multiplier;
    }

    private void CheckMultiplier()
    {

        if (this.MultiplierTimer > MULTIPLIER_TIME)
            return;
            
        this.MultiplierTimer += Time.deltaTime;
        this.MultiplierBar.localScale = new Vector2((MULTIPLIER_TIME - this.MultiplierTimer > 0 ) ? (MULTIPLIER_TIME - this.MultiplierTimer) / MULTIPLIER_TIME : 0, 1);
        if (this.MultiplierTimer >= MULTIPLIER_TIME)
        {
            this.ResetMultiplier();
        }
    }

    public void ResetMultiplier()
    {

        this.MultiplierTimer = MULTIPLIER_TIME + 1f;
        this.Multiplier = MULTIPLIER_INIT;
        this.MultiplierText.text = MULTIPLIER_PREFIX;
        this.MultiplierText.color = Color.white;
        this.MultiplierBar.localScale = new Vector2(0, 1);
    }

    #endregion

    #region End Level

    private void EndLevel()
    {

        if (this.CurrentWave >= this.Waves.Count)
        {
            Debug.Log("Win");
        }
        else
        {
            Debug.Log("Lose");
        }
    }

    #endregion 

    #region Singleton

    private static LevelManager _Instance;
    public static LevelManager Instance
    {
        get
        {
            if (_Instance == null)
            {
                _Instance = FindAnyObjectByType<LevelManager>();
            }
            return _Instance;
        }
    }

    #endregion
}

public struct AttackData
{
    public int Player;
    public int Type;
}