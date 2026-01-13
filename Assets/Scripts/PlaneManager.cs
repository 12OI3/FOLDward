using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using UnityEngine;
using UnityEngine.Windows;

/// <summary>
/// Make PlaneManager singleton
/// </summary>
public class PlaneManager : MonoBehaviour
{
    public static PlaneManager Instance { get; private set; }

    [Header("Audio SFXs")]
    [SerializeField] public AudioClip[] SFX;

    [Header("Animators for P1")]
    public List<GameObject> P1Prefabs;
    public GameObject P1FailurePrefab;
    public List<GameObject> P1SuccessPrefab;

    [Header("Animators for P2")]
    public List<GameObject> P2Prefabs;
    public GameObject P2FailurePrefab;
    public List<GameObject> P2SuccessPrefab;

    // Length of failed sequence animation
    public float ResetAnimationDuration = 0.5f;
    // Length of time player need to wait for plane to launch
    // after successful sequence of input
    public float LastStepDelay = 0f;
    // Length to Adjust tap thereshold for combo
    public float DoubleTapThreshold = 0.25f;

    private List<AnimatorScript>[] ActiveAnimators = { new List<AnimatorScript>(), new List<AnimatorScript>() };
    private string[] PlayerInputSequences = { "", "" };
    private Dictionary<int, float>[] LastTapTimes = { new Dictionary<int, float>(), new Dictionary<int, float>() };
    private bool[] IsPlayerResetting = { false, false };
    private CancellationTokenSource[] SinglePressTokens = { new CancellationTokenSource(), new CancellationTokenSource() };

    // Placeholder for testing
    [Header("--- TESTING ONLY ---")]
    public Transform test_P1_SpawnPoint;
    public Transform test_P2_SpawnPoint;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        Instance = this;
    }
    private void Start()
    {
        // initalize tap time for each player and each buttom
        for (int i = 1; i <= 4; i++)
        {
            LastTapTimes[0][i] = -1f;
            LastTapTimes[1][i] = -1f;
        }
        PrepareNewFoldAttempt(0);
        PrepareNewFoldAttempt(1);
    }

    public void PrepareNewFoldAttempt(int playerID)
    {
        // Clear any old instances
        foreach (var animator in ActiveAnimators[playerID])
        {
            if (animator != null)
            {
                Destroy(animator.gameObject);
            }
        }
        ActiveAnimators[playerID].Clear();

        // Get the correct prefabs and spawn point for the player
        var prefabs = (playerID == 0) ? P1Prefabs : P2Prefabs;
        //var spawnPoint = LevelManager.Instance.Players[playerID].FoldingSpawnPoint;
        var spawnPoint = (playerID == 0) ? test_P1_SpawnPoint : test_P2_SpawnPoint;

        // Instantiate all potential folding planes and store their AnimatorScript component
        foreach (var prefab in prefabs)
        {
            GameObject newInstance = Instantiate(prefab, spawnPoint);
            ActiveAnimators[playerID].Add(newInstance.GetComponent<AnimatorScript>());
        }
    }

    public void ProcessInput(int _playerID, int _buttonID)
    {
        if (IsPlayerResetting[_playerID])
        {
            return;
        }

        // Cancel any pending single-press action
        SinglePressTokens[_playerID].Cancel();
        SinglePressTokens[_playerID] = new CancellationTokenSource();

        string comboInput = CheckForCombo(_playerID, _buttonID);

        // check if combo is detect and update input sequence accordingly
        if (!string.IsNullOrEmpty(comboInput))
        {
            Debug.Log($"Player {_playerID + 1} performed combo: {comboInput}");
            int inputNum = int.Parse(comboInput);
            UpdateInputSequence(_playerID, inputNum, true).Forget();
        }
        else
        {
            LastTapTimes[_playerID][_buttonID] = Time.time;
            SinglePressRoutine(_playerID, _buttonID, SinglePressTokens[_playerID].Token).Forget();
        }
    }

    /// <summary>
    /// Updates the state of both player based on the player's input.
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_input"></param>
    /// <param name="_isCombo"></param>
    /// <returns></returns>
    private async UniTaskVoid UpdateInputSequence(int _playerID, int _input, bool _isCombo)
    {
        // *************** Need a function to check if player could make plane at this time ******
        // Sound related function is commented out
        // if (LevelManager.Instance.Players[playerID].IsPlanePending()) return;

        int oldSequenceLength = PlayerInputSequences[_playerID].Length;
        PlayerInputSequences[_playerID] += _input.ToString();

        Debug.Log($"Player {_playerID + 1} Input Sequence: {PlayerInputSequences[_playerID]}");

        UpdateAnimationState(_playerID, oldSequenceLength);

        var currentSequence = PlayerInputSequences[_playerID];

        if (IsSequenceComplete(_playerID, currentSequence))
        {
            Debug.Log($"Successful Sequence from player {_playerID + 1}");
            int type = GetCompletedSequenceType(_playerID, currentSequence);
            await TriggerSuccessCycle(_playerID, type);
            CleanInputSequence(_playerID);
        }
        else if (!IsSequenceValidPrefix(_playerID, currentSequence))
        {
            SoundManager.instance.PlaySFX(SoundManager.SfxClip.ThrowTrashAway);
            Debug.Log($"Invalid Sequence from player {_playerID + 1}");
            await TriggerFailureCycle(_playerID);
            CleanInputSequence(_playerID);
        }
        else
        {
            if (currentSequence.Length % 2 == 0)
            {
                SoundManager.instance.PlaySFX(SoundManager.SfxClip.CorrectButtonPress);
            }
        }
    }

    /// <summary>
    /// Clear all current player input sequence
    /// </summary>
    /// <param name="_playerID"></param>
    private void CleanInputSequence(int _playerID)
    {
        PlayerInputSequences[_playerID] = "";
    }

    /// <summary>
    /// Call to play the failure animation when player input
    /// invalid sequence
    /// </summary>
    /// <param name="_playerID"></param>
    /// <returns></returns>
    private async UniTask TriggerFailureCycle(int _playerID)
    {
        if (IsPlayerResetting[_playerID]) return;
        IsPlayerResetting[_playerID] = true;

        foreach (var animator in ActiveAnimators[_playerID]) Destroy(animator.gameObject);
        ActiveAnimators[_playerID].Clear();

        var failurePrefab = (_playerID == 0) ? P1FailurePrefab : P2FailurePrefab;
        // var spawnPoint = LevelManager.Instance.Players[_playerID].FoldingSpawnPoint;
        var spawnPoint = (_playerID == 0) ? test_P1_SpawnPoint : test_P2_SpawnPoint;

        if (failurePrefab != null)
        {
            GameObject failureInstance = Instantiate(failurePrefab, spawnPoint);
            await failureInstance.GetComponentInChildren<FailedPlane>().Play();
            Destroy(failureInstance);
        }

        // Re-initialize for the next attempt
        PrepareNewFoldAttempt(_playerID);
        IsPlayerResetting[_playerID] = false;
    }

    /// <summary>
    /// Play the success animation for completed sequence based on the 
    /// type of plane
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_successType"></param>
    /// <returns></returns>
    private async UniTask TriggerSuccessCycle(int _playerID, int _successType)
    {
        if (IsPlayerResetting[_playerID]) return;
        IsPlayerResetting[_playerID] = true;

        foreach (var animator in ActiveAnimators[_playerID])
        {
            Destroy(animator.gameObject);
        }
        ActiveAnimators[_playerID].Clear();

        var successPrefabs = (_playerID == 0) ? P1SuccessPrefab : P2SuccessPrefab;
        // var spawnPoint = LevelManager.Instance.Players[_playerID].FoldingSpawnPoint;
        var spawnPoint = (_playerID == 0) ? test_P1_SpawnPoint : test_P2_SpawnPoint;

        await UniTask.Delay(TimeSpan.FromSeconds(LastStepDelay));

        if (_successType < successPrefabs.Count && successPrefabs[_successType] != null)
        {
            GameObject successInstance = Instantiate(successPrefabs[_successType], spawnPoint);
            
            AttackData data = new();
            data.Player = _playerID;
            data.Type = _successType;
            await successInstance.GetComponent<SuccessPlane>().Play(data);
            Destroy(successInstance);
        }

        PrepareNewFoldAttempt(_playerID);
        IsPlayerResetting[_playerID] = false;
    }

    /// <summary>
    /// Update animators to play arbitrary amount of steps when a button is pressed
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_startStep"></param>
    public void UpdateAnimationState(int _playerID, int _startStep)
    {
        if (IsPlayerResetting[_playerID]) return;

        string currentInput = PlayerInputSequences[_playerID];
        var animators = ActiveAnimators[_playerID];

        for (int i = _startStep; i < currentInput.Length; i++)
        {
            /*
            foreach (var animator in animators)
            {
                if (animator == null) continue;

                if (animator.gameObject.activeSelf && animator.TriggerSequence.StartsWith(currentInput.Substring(0, i + 1)))
                {
                    animator.PlayAnimation(i);
                }
                else
                {
                    animator.gameObject.SetActive(false);
                }
            }
            */
            string stepInput = currentInput.Substring(0, i + 1);

            var validAnimators = animators
                .Where(a => a != null && a.gameObject.activeSelf && a.TriggerSequence.StartsWith(stepInput))
                .ToList();

            AnimatorScript animatorToDisplay = validAnimators.FirstOrDefault();

            foreach (var animator in animators)
            {
                if (animator == null || !animator.gameObject.activeSelf) continue;

                if (validAnimators.Contains(animator))
                {

                    animator.PlayAnimation(i);

                    animator.SetVisibility(animator == animatorToDisplay);
                }
                else
                {
                    animator.gameObject.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// CHeck if player is pressing a single button or a combo
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_buttonID"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    private async UniTaskVoid SinglePressRoutine(int _playerID, int _buttonID, CancellationToken token)
    {
        await UniTask.Delay(TimeSpan.FromSeconds(DoubleTapThreshold), cancellationToken: token);

        // If there is no combo, perform the single press
        if (token.IsCancellationRequested) return;

        UpdateInputSequence(_playerID, _buttonID, false).Forget();
    }

    /// <summary>
    /// Check for player input to identify if there exist any combo
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_buttonID"></param>
    /// <returns></returns>
    private string CheckForCombo(int _playerID, int _buttonID)
    {
        var lastTaps = LastTapTimes[_playerID];

        // Check for combos based on the current button press
        if (_buttonID == 1)
        {
            if (Time.time - lastTaps[2] < DoubleTapThreshold)
            {
                lastTaps[2] = -1f;
                return "6";
            }
            if (Time.time - lastTaps[3] < DoubleTapThreshold)
            {
                lastTaps[3] = -1f;
                return "7";
            }
        }
        else if (_buttonID == 2)
        {
            if (Time.time - lastTaps[1] < DoubleTapThreshold)
            {
                lastTaps[1] = -1f;
                return "6";
            }
            if (Time.time - lastTaps[4] < DoubleTapThreshold)
            {
                lastTaps[4] = -1f;
                return "8";
            }
        }
        else if (_buttonID == 3)
        {
            if (Time.time - lastTaps[1] < DoubleTapThreshold)
            {
                lastTaps[1] = -1f;
                return "7";
            }
            if (Time.time - lastTaps[4] < DoubleTapThreshold)
            {
                lastTaps[4] = -1f;
                return "9";
            }
        }
        else if (_buttonID == 4)
        {
            if (Time.time - lastTaps[2] < DoubleTapThreshold)
            {
                lastTaps[2] = -1f;
                return "8";
            }
            if (Time.time - lastTaps[3] < DoubleTapThreshold)
            {
                lastTaps[3] = -1f;
                return "9";
            }
        }

        return null; // No combo found
    }

    /// <summary>
    /// Return the completed sequence type based on the input sequence
    /// Return -1 if sequence is invalid
    /// </summary>
    /// <param name="_playerID"> 0 for player 1, 1 for player 2</param>
    /// <param name="_sequence"></param>
    /// <returns></returns>
    public int GetCompletedSequenceType(int _playerID, string _sequence)
    {
        var animators = ActiveAnimators[_playerID];
        AnimatorScript completedAnimator = animators.FirstOrDefault(a => a != null && a.TriggerSequence == _sequence);
        return completedAnimator != null ? completedAnimator.SuccessType : -1;
    }

    /// <summary>
    /// Check if the input is a valid start
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_currentInput"></param>
    /// <returns></returns>
    public bool IsSequenceValidPrefix(int _playerID, string _currentInput)
    {
        var animators = ActiveAnimators[_playerID];
        return animators.Any(a => a != null && a.TriggerSequence.StartsWith(_currentInput));
    }

    /// <summary>
    /// Check if sequence is complete and valid
    /// </summary>
    /// <param name="_playerID"></param>
    /// <param name="_currentInput"></param>
    /// <returns></returns>
    public bool IsSequenceComplete(int _playerID, string _currentInput)
    {
        var animators = ActiveAnimators[_playerID];
        return animators.Any(a => a != null && a.TriggerSequence == _currentInput);
    }

    /// <summary>
    /// Set player transform as spawnpoint
    /// </summary>
    /// <param name="_players">Player</param>
    public void SetPlayerAsSpawnPoint(Player _player)
    {

        if (_player.GetPlayerID() == 0)
        {
            this.test_P1_SpawnPoint = _player.transform;
        }
        else if (_player.GetPlayerID() == 1)
        {
            this.test_P2_SpawnPoint = _player.transform;
        }
    }
}
