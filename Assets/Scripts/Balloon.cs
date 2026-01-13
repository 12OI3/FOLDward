using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Balloon : MonoBehaviour
{

    private const float BALLOON_INIT_X = 0;
    private const float BALLOON_INIT_Z = 15;
    private const float BALLOON_INIT_Y = 0.5f;

    private const int BALLOON_MAX_X = 8;
    private const int BALLOON_MAX_Y = 4;
    private const int BALLOON_Max_Z = 10;

    private const float BALLOON_GAP_X = 1f;
    private const float BALLOON_GAP_Y = 1f;
    private const float BALLOON_GAP_Z = 2f;

    [SerializeField] private int BalloonID;
    [SerializeField] private BalloonType BalloonType;
    [SerializeField] private string BalloonUsageVariable;
    [SerializeField] private int BalloonPriority;
    [SerializeField] private List<Balloon> CurrentCollisions;
    [SerializeField] private Vector3Int Position;
    [SerializeField] private List<Renderer> Renderers;
    [SerializeField] private GameObject NormalModel;
    [SerializeField] private GameObject WideModel;
    [SerializeField] private Sprite TypeAIcon;
    [SerializeField] private Sprite TypeBIcon;
    [SerializeField] private Sprite TypeCIcon;
    [SerializeField] private Material GoldMat;

    
    [SerializeField] private Image MainIcon;
    [SerializeField] private Image LeftIcon;
    [SerializeField] private Image RightIcon;
    [SerializeField] private Image MidSplit;
    [SerializeField] private TextMeshProUGUI CountingText;
    [SerializeField] private TextMeshProUGUI QuestionText;

    void OnCollisionEnter(Collision collision)
    {
        try
        {

            if (this.CurrentCollisions == null)this.CurrentCollisions = new();
            this.CurrentCollisions.Add(collision.gameObject.GetComponent<Balloon>());
        }catch{}
    }

    void OnCollisionExit(Collision collision)
    {
        try
        {
            
            if (this.CurrentCollisions == null)this.CurrentCollisions = new();
            this.CurrentCollisions.Remove(collision.gameObject.GetComponent<Balloon>());
        }catch{}
    }

    public async Task InitializeBalloon(int _id, BalloonPreset _preset, Wave _wave)
    {
        this.BalloonID = _id;
        this.BalloonType = _preset.Type;
        this.BalloonUsageVariable = "";
        
        this.Position = new Vector3Int(
            Math.Abs(_preset.Position.x) > BALLOON_MAX_X ? UnityEngine.Random.Range(-BALLOON_MAX_X, BALLOON_MAX_X + 1) : _preset.Position.x,
            Math.Abs(_preset.Position.y) > BALLOON_MAX_Y ? UnityEngine.Random.Range(-BALLOON_MAX_Y, BALLOON_MAX_Y + 1) : _preset.Position.y,
            _preset.Position.z < 0 || _preset.Position.z > BALLOON_Max_Z ? UnityEngine.Random.Range(0, BALLOON_Max_Z + 1) : _preset.Position.z
        );

        this.EnableBalloon();
        this.DisableBalloon();

        while (!await this.SetPosition(this.Position))
        {
            this.Position += Vector3Int.forward;
        }
    }

    private async Task<bool> SetPosition(Vector3Int _pos)
    {

        this.transform.position = new Vector3(
            BALLOON_INIT_X + _pos.x * BALLOON_GAP_X,
            BALLOON_INIT_Y + _pos.y * BALLOON_GAP_Y,
            BALLOON_INIT_Z + _pos.z * BALLOON_GAP_Z
        );

        await Task.Delay(100);

        foreach (Balloon balloon in this.CurrentCollisions)
        {
            if (balloon.Position.z == _pos.z)
            {
                return false;
            }
        }

        return true;
    }

    public void UpdateBalloon()
    {

        if (!Application.isPlaying)
            return;
            
        if (this.CalculateAboveAndBalloons().Item1 == 0)
        {
            this.EnableBalloon();
        }
        else
        {
            this.DisableBalloon();
        }
    }

    public void EnableBalloon()
    {

        this.GetComponentInChildren<CanvasGroup>().alpha = 1;
        switch (this.BalloonType)
        {

            case BalloonType.NormalA:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.NormalBalloonColor;
                }
                this.MainIcon.sprite = this.TypeAIcon;
                break;
            case BalloonType.NormalB:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.NormalBalloonColor;
                }
                this.MainIcon.sprite = this.TypeBIcon;
                break;
            case BalloonType.NormalC:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.NormalBalloonColor;
                }
                this.MainIcon.sprite = this.TypeCIcon;
                break;
            case BalloonType.BigA3:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.BigBalloonColor;
                }
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.MainIcon.sprite = this.TypeAIcon;
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                break;
            case BalloonType.BigB3:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.BigBalloonColor;
                }
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.MainIcon.sprite = this.TypeBIcon;
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                break;
            case BalloonType.BigC3:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.BigBalloonColor;
                }
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.MainIcon.sprite = this.TypeCIcon;
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                break;
            case BalloonType.DoubleAA:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeAIcon;
                this.RightIcon.sprite = this.TypeAIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleBB:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeBIcon;
                this.RightIcon.sprite = this.TypeBIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleCC:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeCIcon;
                this.RightIcon.sprite = this.TypeCIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleAB:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeAIcon;
                this.RightIcon.sprite = this.TypeBIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleAC:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeAIcon;
                this.RightIcon.sprite = this.TypeCIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleBA:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeBIcon;
                this.RightIcon.sprite = this.TypeAIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleBC:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeBIcon;
                this.RightIcon.sprite = this.TypeCIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleCA:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeCIcon;
                this.RightIcon.sprite = this.TypeAIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.DoubleCB:
                this.NormalModel.SetActive(false);
                this.WideModel.SetActive(true);
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.material.color = GameManager.Instance.WideBalloonColor;
                }
                this.transform.localScale = new Vector3(2, 1, 1);
                this.MainIcon.enabled = false;
                this.LeftIcon.enabled = !this.BalloonUsageVariable.Contains("0");
                this.RightIcon.enabled = !this.BalloonUsageVariable.Contains("1");
                this.LeftIcon.sprite = this.TypeCIcon;
                this.RightIcon.sprite = this.TypeBIcon;
                this.MidSplit.enabled = true;
                break;
            case BalloonType.GoldA:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.SetMaterials(new() { this.GoldMat });
                }
                this.MainIcon.enabled = false;
                this.QuestionText.enabled = true;
                break;
            case BalloonType.GoldB:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.SetMaterials(new() { this.GoldMat });
                }
                this.MainIcon.enabled = false;
                this.QuestionText.enabled = true;
                break;
            case BalloonType.GoldC:
                foreach (Renderer renderer in this.Renderers)
                {
                    renderer.SetMaterials(new() { this.GoldMat });
                }
                this.MainIcon.enabled = false;
                this.QuestionText.enabled = true;
                break;
            default:
                break;
        }
    }

    public void DisableBalloon()
    {

        this.GetComponentInChildren<CanvasGroup>().alpha = 0;
        foreach (Renderer renderer in this.Renderers)
        {
            renderer.material.color = Color.gray;
        }
    }

    public (bool, BalloonType, int, int) GetPriorityData(AttackData _data)
    {

        (bool isAttackable, BalloonType type, int blocks, int distance) data = new();
        data.isAttackable = this.CalculateAboveAndBalloons().Item1 == 0 && this.IsTypeCanBeAttackBy(_data);
        data.type = this.BalloonType;
        data.blocks = this.CalculateAboveAndBalloons().Item2;
        data.distance = _data.Player == 0 ? BALLOON_MAX_X + this.Position.x : BALLOON_MAX_X - this.Position.x;

        return data;
    }

    public (int, int) CalculateAboveAndBalloons()
    {

        int top = 0; 
        int bottom = 0; 
        List<Balloon> list = new();
        foreach (Balloon balloon in this.CurrentCollisions)
        {
            if (balloon != null)
            {
                list.Add(balloon);
                if (balloon.transform.position.z < this.transform.position.z)
                {
                    top++;
                }
                else if (balloon.transform.position.z > this.transform.position.z)
                {
                    bottom++;
                }
            }
        }
        this.CurrentCollisions = list;

        return (top, bottom);
    }

    public bool IsTypeCanBeAttackBy(AttackData _data)
    {

        bool result = false;
        switch (this.BalloonType)
        {

            case BalloonType.NormalA:
                result = _data.Type == 0;
                break;
            case BalloonType.NormalB:
                result = _data.Type == 1;
                break;
            case BalloonType.NormalC:
                result = _data.Type == 2;
                break;
            case BalloonType.BigA3:
                result = _data.Type == 0;
                break;
            case BalloonType.BigB3:
                result = _data.Type == 1;
                break;
            case BalloonType.BigC3:
                result = _data.Type == 2;
                break;
            case BalloonType.DoubleAA:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleBB:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleCC:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleAB:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleAC:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleBA:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleBC:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleCA:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.DoubleCB:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    result = true;
                }
                break;
            case BalloonType.GoldA:
                result = _data.Type == 0;
                break;
            case BalloonType.GoldB:
                result = _data.Type == 1;
                break;
            case BalloonType.GoldC:
                result = _data.Type == 2;
                break;
            default:
                break;
        }

        return result;
    }

    public bool TryPopBalloon(AttackData _data)
    {

        bool result = true;
        switch (this.BalloonType)
        {

            case BalloonType.BigA3:
                this.BalloonUsageVariable += '!';
                SoundManager.instance.PlaySFX(SoundManager.SfxClip.BalloonShrink);
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.BigB3:
                this.BalloonUsageVariable += '!';
                SoundManager.instance.PlaySFX(SoundManager.SfxClip.BalloonShrink);
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.BigC3:
                this.BalloonUsageVariable += '!';
                SoundManager.instance.PlaySFX(SoundManager.SfxClip.BalloonShrink);
                this.transform.localScale = new Vector3((2f - this.BalloonUsageVariable.Length), (2f - this.BalloonUsageVariable.Length), 1);
                this.CountingText.text = this.BalloonUsageVariable.Length == 2 ? "" : "X" + (2 - this.BalloonUsageVariable.Length);
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleAA:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleBB:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleCC:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleAB:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleAC:
                if (_data.Player == 0 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleBA:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleBC:
                if (_data.Player == 0 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleCA:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 0 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            case BalloonType.DoubleCB:
                if (_data.Player == 0 && _data.Type == 2 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.LeftIcon.enabled = false;
                }
                else if (_data.Player == 1 && _data.Type == 1 && !this.BalloonUsageVariable.Contains(_data.Player.ToString()))
                {
                    this.BalloonUsageVariable += _data.Player.ToString();
                    this.RightIcon.enabled = false;
                }
                result = this.BalloonUsageVariable.Length == 2;
                break;
            default:
                break;
        }

        return result;
    }

    public int GetBalloonScore()
    {

        int result = 0;
        switch (this.BalloonType)
        {

            case BalloonType.NormalA:
                result = 100;
                break;
            case BalloonType.NormalB:
                result = 100;
                break;
            case BalloonType.NormalC:
                result = 100;
                break;
            case BalloonType.BigA3:
                result = 500;
                break;
            case BalloonType.BigB3:
                result = 500;
                break;
            case BalloonType.BigC3:
                result = 500;
                break;
            case BalloonType.DoubleAA:
                result = 300;
                break;
            case BalloonType.DoubleBB:
                result = 300;
                break;
            case BalloonType.DoubleCC:
                result = 300;
                break;
            case BalloonType.DoubleAB:
                result = 300;
                break;
            case BalloonType.DoubleAC:
                result = 300;
                break;
            case BalloonType.DoubleBA:
                result = 300;
                break;
            case BalloonType.DoubleBC:
                result = 300;
                break;
            case BalloonType.DoubleCA:
                result = 300;
                break;
            case BalloonType.DoubleCB:
                result = 300;
                break;
            case BalloonType.GoldA:
                result = 1000;
                break;
            case BalloonType.GoldB:
                result = 1000;
                break;
            case BalloonType.GoldC:
                result = 1000;
                break;
            default:
                break;
        }

        return result;
    }

    public int GetBalloonID() => this.BalloonID;
}

public enum BalloonType
{

    None,
    NormalA,
    NormalB,
    NormalC,

    BigA3,
    BigB3,
    BigC3,

    GoldA,
    GoldB,
    GoldC,

    DoubleAA,
    DoubleBB,
    DoubleCC,
    DoubleAB,
    DoubleAC,
    DoubleBA,
    DoubleBC,
    DoubleCA,
    DoubleCB,
}