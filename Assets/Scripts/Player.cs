using UnityEngine;

public class Player : MonoBehaviour
{

    [SerializeField] private int PlayerID;
    [SerializeField] public Transform FoldingSpawnPoint;

    public void InitializePlayer(int _id)
    {
        this.PlayerID = _id;
    }

    public int GetPlayerID() => this.PlayerID;
}
