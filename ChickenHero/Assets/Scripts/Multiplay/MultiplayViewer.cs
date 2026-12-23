using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using HughUtility.Observer;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine.SocialPlatforms.Impl;

public class MultiplayViewer : MonoBehaviour
{
    [SerializeField] private TMP_Text localHPText;
    [SerializeField] private TMP_Text localScoreText;
    [SerializeField] private TMP_Text remoteScoreText;

    [SerializeField] private GameObject bloodEffectPanel;

    private int localHP = 0;
    private int localScore = 0;
    private int remoteScore = 0;

    private CameraShake cameraShake;

    private void Start()
    {
        InitMultiPlayCanvas();
    }


    private void InitMultiPlayCanvas()
    {
        localScore = 0;

        DisplayUpdate();

        localScoreText.text = localScore.ToString();
        remoteScoreText.text = 0.ToString();

        cameraShake = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<CameraShake>();
    }

    private void DisplayUpdate()
    {
        localHPText.text = "HP: " + localHP.ToString();
        localScoreText.text = "나: " + localScore.ToString();
    }

    #region Exit Button - Multiplay Scene
    public async void ExitMultiplayGame()
    {
        await MatchManager.GetInstance.QuickMatch();
        GameManager.GetInstance.GameEnd();
        SceneController.GetInstance.GoToScene("Lobby").Forget();
    }
    #endregion

    private void SendLocalScoreToServer()
    {
        string jsonData = MatchDataJson.Score(this.localScore);
        MatchManager.GetInstance.SendMatchState(OpCodes.Score, jsonData);
    }
    public void UpdateHPText(int playerHP)
    {
        this.localHP = playerHP;
        DisplayUpdate();
    }

    public void UpdateLocalScoreText(int score)
    {
        this.localScore = score;
        SendLocalScoreToServer();
        DisplayUpdate();
    }

    public void UpdateRemoteScoreText(int score)
    {
        this.remoteScore = score;
        remoteScoreText.text = "상대: " + remoteScore.ToString();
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
