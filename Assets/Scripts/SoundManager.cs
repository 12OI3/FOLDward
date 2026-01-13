using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
/// <summary>
/// Singleton class for managing background music and sound effect in game
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance { get; private set; }

    public enum SfxClip
    {
        BalloonExplosion,
        CountDown,
        Score,
        CorrectButtonPress,
        PlaneExplosion,
        GameEnd,
        RobotArmMovingV1,
        RobotArmMovingV2,
        RobotArmMovingV3,
        ThrowTrashAway,
        PlaneLaunch,
        BalloonShrink
    }

    public enum BackgroundClip
    {
        PreGame,
        WindAndSeaAmbiance,
        WarZoneAmbiance,
        DuringGamePart1,
        DuringGamePart2,
        DuringGamePart2Loop,
        IntenseMusic
    }

    [SerializeField] private AudioSource[] backgroundSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip[] sfxClipList;
    [SerializeField] private AudioClip[] backgroundClipList;

    private CancellationTokenSource MusicSequence;
    private List<AudioSource> LoopingSource = new List<AudioSource>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this.gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }
    private void Start()
    {
        PlayPreGameMusic();
    }
    private void OnDestroy()
    {
        MusicSequence?.Cancel();
        MusicSequence?.Dispose();
    }

    /// <summary>
    /// Play a short audio clip for sound effect
    /// </summary>
    public void PlaySFX(SfxClip clip)
    {
        sfxSource.PlayOneShot(sfxClipList[(int)clip]);
    }

    public void PlayPreGameMusic()
    {
        ResetSound();
        AudioSource source = PlayBackground(BackgroundClip.PreGame, true);
        if (source != null) LoopingSource.Add(source);
    }

    /// <summary>
    /// method used to call for change of state of background music in game
    /// </summary>
    public void StartInGameMusic()
    {
        ResetSound();

        AudioSource windSeaSource = PlayBackground(BackgroundClip.WindAndSeaAmbiance, true);
        AudioSource warZoneSource = PlayBackground(BackgroundClip.WarZoneAmbiance, true);
        if (windSeaSource != null) LoopingSource.Add(windSeaSource);
        if (warZoneSource != null) LoopingSource.Add(warZoneSource);

        MusicSequence = new CancellationTokenSource();
        PlayEarlyGameSequenceAsync(MusicSequence.Token).Forget();
    }

    /// <summary>
    /// start playing the intense music on loop untill the end 
    /// </summary>
    public void StartIntenseMusic()
    {
        // Cancel the running music sequence task
        MusicSequence?.Cancel();
        MusicSequence?.Dispose();
        MusicSequence = null;

        AudioClip oldLoopClip = backgroundClipList[(int)BackgroundClip.DuringGamePart2Loop];
        AudioSource mainMusicSource = LoopingSource.Find(s => s.clip == oldLoopClip);
        if (mainMusicSource != null)
        {
            StopAndClearSource(mainMusicSource);
            LoopingSource.Remove(mainMusicSource);
        }

        AudioSource intenseSource = PlayBackground(BackgroundClip.IntenseMusic, true);
        if (intenseSource != null) LoopingSource.Add(intenseSource);
    }

    /// <summary>
    /// Async method to handle the main game music sequence.
    /// </summary>
    private async UniTaskVoid PlayEarlyGameSequenceAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Play Part 1 and wait for it to finish
            AudioSource source = PlayBackground(BackgroundClip.DuringGamePart1, false);
            if (source == null) return;
            await UniTask.WaitWhile(() => source.isPlaying, cancellationToken: cancellationToken);

            // Play Part 2 and wait for it to finish
            source = PlayBackground(BackgroundClip.DuringGamePart2, false);
            if (source == null) return;
            await UniTask.WaitWhile(() => source.isPlaying, cancellationToken: cancellationToken);

            // Play the looping part
            AudioSource loopSource = PlayBackground(BackgroundClip.DuringGamePart2Loop, true);
            if (loopSource != null) LoopingSource.Add(loopSource);
        }
        catch (System.OperationCanceledException)
        {
            Debug.Log("Music sequence was cancelled.");
        }
    }
    
    // reset all music and looping sequence
    public void ResetSound() { 
        MusicSequence?.Cancel();
        MusicSequence?.Dispose();
        MusicSequence = null;

        foreach (var source in backgroundSource)
        {
            StopAndClearSource(source);
        }
        LoopingSource.Clear();
    }
    
    /// <summary>
    /// Play background music, looping is dependent on the parameters
    /// </summary>
    /// <param name="_clip"></param>
    /// <param name="_isLoop"></param>
    /// <returns></returns>
    private AudioSource PlayBackground(BackgroundClip _clip, bool _isLoop) {
        foreach (var source in backgroundSource)
        {
            if (!source.isPlaying)
            {
                source.clip = backgroundClipList[(int)_clip];
                source.loop = _isLoop;
                source.Play();
                return source;
            }
        }
        return null;
    }

    /// <summary>
    /// Clear the audio clip in audio source
    /// </summary>
    /// <param name="source"></param>
    private void StopAndClearSource(AudioSource source)
    {
        if (source != null && source.isPlaying)
        {
            source.Stop();
            source.clip = null;
        }
    }
}
