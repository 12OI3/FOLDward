using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

public class LeaderBoard : MonoBehaviour
{

    [SerializeField] private Animator Animatior;
    [SerializeField] private TextMeshProUGUI PlayerRankName;
    [SerializeField] private TextMeshProUGUI PlayerRankScore;
    [SerializeField] private GameObject RankNameParent;
    [SerializeField] private GameObject RankScoreParent;
    private List<TextMeshProUGUI> RankNames;
    private List<TextMeshProUGUI> RankScores;

    public async UniTask LeaderBoardFlow(int _score)
    {
        SoundManager.instance.PlayPreGameMusic();

        this.RankNames = this.RankNameParent.GetComponentsInChildren<TextMeshProUGUI>().ToList();
        this.RankScores = this.RankScoreParent.GetComponentsInChildren<TextMeshProUGUI>().ToList();

        List<RankItem> list = new();
        for (int i = 0; i < 5; i++)
        {

            RankItem item = new();
            item.Name = PlayerPrefs.GetString("RankName" + i, "___&___");
            item.Score = PlayerPrefs.GetInt("RankScore" + i, 0);
            list.Add(item);
        }

        int playerRank = -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Score <= _score)
            {
                playerRank = i;
                break;
            }
        }

        if (playerRank != -1)
        {

            RankItem item = new();
            item.Name = "___&___";
            item.Score = _score;
            list.Insert(playerRank, item);
            while (list.Count > 5)
            {
                list.RemoveAt(list.Count - 1);
            }
        }

        for (int i = 0; i < list.Count; i++)
        {
            this.RankNames[i].text = list[i].Name.ToUpper();
            this.RankScores[i].text = "" + list[i].Score;
        }
        this.PlayerRankName.text = "___&___";
        this.PlayerRankScore.text = "" + _score;

        int counter = 0;
        List<char> names = new() { '_', '_', '_', '_', '_', '_' };
        while (counter < 6)
        {

            char pressChar = '_';
            while (pressChar == '_')
            {
                for (int i = (int)KeyCode.A; i <= (int)KeyCode.Z; i++)
                {

                    if (Input.GetKeyDown((KeyCode)i))
                    {

                        pressChar = (char)('a' + i - (int)KeyCode.A); ;
                        break;
                    }
                }
                await UniTask.NextFrame();
            }
            names[counter] = pressChar;
            counter++;

            this.PlayerRankName.text = ("" + names[0] + names[1] + names[2] + '&' + names[3] + names[4] + names[5]).ToUpper();
            if (playerRank != -1)
            {
                this.RankNames[playerRank].text = ("" + names[0] + names[1] + names[2] + '&' + names[3] + names[4] + names[5]).ToUpper();
            }
            await UniTask.NextFrame();
        }

        if (playerRank != -1)
        {

            RankItem item = new();
            item.Name = this.RankNames[playerRank].text;
            item.Score = _score;
            list[playerRank] = item;
        }

        for (int i = 0; i < list.Count; i++)
        {

            PlayerPrefs.SetString("RankName" + i, list[i].Name);
            PlayerPrefs.SetInt("RankScore" + i, list[i].Score);
        }

        await UniTask.Delay(1000);
        //this.Animatior.SetTrigger("Exit");
        //await UniTask.Delay(1000);
    }

    [Serializable]
    private struct RankItem
    {
        public string Name;
        public int Score;
    }
}