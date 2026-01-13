using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "WaveSO", menuName = "WaveSO")]
public class WaveSO : ScriptableObject
{

    public int WaveID;
    public float Time;
    public string ClearText;
    public string ClearSubText;

    [Header("Choose a type and position, X should be -8~8, Y should be -4~4, Z should be 0~3. Stacked will be pushed and outside range will be random.")]
    [SerializeField] public List<BalloonPreset> BalloonPresets;
}

[Serializable]
public struct BalloonPreset
{

    public BalloonType Type;
    public Vector3Int Position;
}