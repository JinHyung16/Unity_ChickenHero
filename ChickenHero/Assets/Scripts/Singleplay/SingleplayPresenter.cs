using Cysharp.Threading.Tasks.Triggers;
using HughUtility.Observer;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SingleplayPresenter : MonoBehaviour
{
    #region Static
    public static SingleplayPresenter GetInstance;
    private void Awake()
    {
        GetInstance = this;
    }
    #endregion

    [SerializeField] private SingleplayViewer singleplayViewer;
    public int playerHP { get; set; }

    private int score;

    private int curStage = 1;
    private bool isStageClear = false;

    private int clearEnemyCount = 25;
    private int enemyDiedCntInStage = 0;

    private int earnAmountOfGold = 0;
    private void Start()
    {
        score = 0;
        clearEnemyCount = DataManager.GetInstance.GetEndGameRuleEnemyCount(curStage);
    }

    public void InitSinglePlayStart()
    {
        singleplayViewer.UpdateHPText(playerHP);
        singleplayViewer.UpdateScoreText(score);
    }

    public void UpdateHPInSingleplay(int hp)
    {
        playerHP -= hp;

        singleplayViewer.UpdateHPText(playerHP);
        singleplayViewer.GetDamaged();

        if (playerHP <= 0)
        {
            GameManager.GetInstance.GameEnd();
        }
    }

    public void UpdateScoreInSingleplay()
    {
        score++;
        singleplayViewer.UpdateScoreText(score);
    }

    public void UpdateEnemyDown()
    {
        enemyDiedCntInStage++;
        isStageClear = false;
        if (clearEnemyCount <= enemyDiedCntInStage)
        {
            isStageClear = true;
            StageClearAndStageUp();
        }
        singleplayViewer.UpdateEnemyDownCountAndStageText(isStageClear, curStage);
    }

    private void StageClearAndStageUp()
    {
        curStage += 1;
        if (DataManager.GetInstance.isEndStageNum < curStage)
        {
            GameManager.GetInstance.GameEnd();
            return;
        }
        enemyDiedCntInStage = 0;
        clearEnemyCount = DataManager.GetInstance.GetEndGameRuleEnemyCount(curStage);
    }


    public void UpdateGameResultWhenEnd()
    {
        earnAmountOfGold = (score % 10) * curStage;
        DataManager.GetInstance.Gold += earnAmountOfGold;
        singleplayViewer.ResultGameText(curStage, score, earnAmountOfGold);
    }
}
