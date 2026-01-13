using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{

    [SerializeField] private MainMenu MainMenu;
    [SerializeField] private Transform LeaderBoardParent;
    [SerializeField] private GameObject LeaderBoardPrefab;
    [SerializeField] private GameObject CameraObject;
    // [SerializeField] private GameObject CreditScreen;
    [SerializeField] public Color MainColor;
    [SerializeField] public Color NormalBalloonColor;
    [SerializeField] public Color WideBalloonColor;
    [SerializeField] public Color BigBalloonColor;


    void Update()
    {

    }

    public async UniTask RunLevel(int _jump = 0)
    {

        await SceneManager.LoadSceneAsync("Level", LoadSceneMode.Additive);
        int score = await LevelManager.Instance?.LevelFlow(_jump);
        await SceneManager.UnloadSceneAsync("Level");

        GameObject leaderboard = Instantiate(this.LeaderBoardPrefab, this.LeaderBoardParent);
        // CreditScreen.SetActive(true);
        // CreditScreen.GetComponent<Animator>().Play("LeaderBoardIn");
        await leaderboard.GetComponent<LeaderBoard>().LeaderBoardFlow(score);
        leaderboard.GetComponent<Animator>().SetTrigger("Exit");
        // CreditScreen.GetComponent<Animator>().Play("LeaderBoardOut");
        await UniTask.Delay(1000);
        // CreditScreen.SetActive(false);
        Destroy(leaderboard);

        _ = this.MainMenu.MenuFlow();
    }

    public async UniTask CameraShake()
    {

        float timer = 0.1f;
        while (timer > 0)
        {
            this.CameraObject.transform.localPosition = Random.insideUnitSphere * 0.05f;
            timer -= Time.deltaTime;
            await UniTask.NextFrame();
        }
        this.CameraObject.transform.localPosition = Vector3.zero;
    }

    #region Singleton

    private static GameManager _Instance;
    public static GameManager Instance
    {
        get
        {
            if (_Instance == null)
            {
                _Instance = FindAnyObjectByType<GameManager>();
            }
            return _Instance;
        }
    }

    #endregion
}
