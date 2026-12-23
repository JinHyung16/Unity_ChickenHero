using TMPro;
using UnityEngine;
using HughUtility;
using HughUtility.Observer;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;

public class SingleplayViewer : MonoBehaviour
{
    [SerializeField] private TMP_Text playerScoreTxt;
    [SerializeField] private TMP_Text playerHPTxt;
    [SerializeField] private TMP_Text stageInfoTxt;

    [SerializeField] private GameObject stageClearPanel;

    [SerializeField] private GameObject bloodEffectPanel;

    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultStageTxt;
    [SerializeField] private TMP_Text resultScoreTxt;
    [SerializeField] private TMP_Text resultGoldTxt;

    private int playerHp = 0;
    private int playerScore = 0;
    private int curStage = 1;

    private CameraShake cameraShake;

    private void Start()
    {
        InitSinglePlayCanvas();
    }

    private void InitSinglePlayCanvas()
    {
        GameManager.GetInstance.GameStart();
        playerScore = 0;
        DisplayUpdate();

        cameraShake = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<CameraShake>();

        bloodEffectPanel.SetActive(false);
        stageClearPanel.SetActive(false);
        resultPanel.SetActive(false);

        stageInfoTxt.text = "Stage: " + 1.ToString();
    }

    private void DisplayUpdate()
    {
        playerHPTxt.text = "HP: " + playerHp.ToString();
        playerScoreTxt.text = "점수: " + playerScore.ToString();
    }
    public void ExitSingleGame()
    {
        GameManager.GetInstance.GameEnd();
    }

    public void UpdateHPText(int playerHP)
    {
        this.playerHp = playerHP;
        DisplayUpdate();
    }

    public void UpdateScoreText(int score)
    {
        this.playerScore = score;
        DisplayUpdate();
    }

    public void UpdateEnemyDownCountAndStageText(bool isStageClear, int stage)
    {
        if (isStageClear)
        {
            curStage = stage;
            OpenStageClearPanel().Forget();
        }
        else
        {
            stageInfoTxt.text = "Stage: " + stage.ToString();
            stageClearPanel.SetActive(false);
        }
    }

    private async UniTaskVoid OpenStageClearPanel()
    {
        stageClearPanel.SetActive(true);
        await UniTask.Delay(TimeSpan.FromSeconds(1.0f), cancellationToken: this.GetCancellationTokenOnDestroy());
        stageInfoTxt.text = "Stage: " + curStage.ToString(); ;
        stageClearPanel.SetActive(false);
    }

    public void ResultGameText(int stage, int score, int gold)
    {
        resultStageTxt.text = "클리어 단계: " + stage.ToString();
        resultScoreTxt.text = "획득한 점수: " + score.ToString();
        resultGoldTxt.text = "획득한 골드: " + gold.ToString();
        ResultPanelAutoActiveMode().Forget();

    }

    private async UniTaskVoid ResultPanelAutoActiveMode()
    {
        resultPanel.SetActive(true);
        await UniTask.Delay(TimeSpan.FromSeconds(2.0f), cancellationToken: this.GetCancellationTokenOnDestroy());
        resultPanel.SetActive(false);
        SceneController.GetInstance.GoToScene("Lobby").Forget();
    }

    public void GetDamaged()
    {
        BloodEffectTask().Forget();
        if (cameraShake != null)
        {
            cameraShake.CameraShaking();
        }
    }

    private async UniTaskVoid BloodEffectTask()
    {
        bloodEffectPanel.SetActive(true);
        await UniTask.Delay(TimeSpan.FromSeconds(0.2f), cancellationToken: this.GetCancellationTokenOnDestroy());
        bloodEffectPanel.SetActive(false);
    }
}