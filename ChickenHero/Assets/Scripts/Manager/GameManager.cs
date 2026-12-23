using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HughGeneric;
using System;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;

sealed class GameManager : Singleton<GameManager>, IDisposable
{
    public bool isSingleplay { get; set; } = false;

    [SerializeField] private GameObject offLinePlayerPrefab;
    [SerializeField] private Vector3 playerSpawnPoint;

    private GameObject offlinePlayer = null;

    private void Start()
    {
        if (offLinePlayerPrefab == null)
        {
            offLinePlayerPrefab = Resources.Load("Player/Offline Player") as GameObject;
        }
        playerSpawnPoint = new Vector3(0, -5.5f, 0);
    }

    #region IDisposable Interface 구현
    public void Dispose()
    {
        Destroy(offlinePlayer);
        GC.SuppressFinalize(offlinePlayer);
    }
    #endregion

    public void GameStart()
    {
        if (isSingleplay)
        {
            offlinePlayer = Instantiate(offLinePlayerPrefab);
            offlinePlayer.transform.SetParent(this.gameObject.transform);
            offlinePlayer.SetActive(true);
            offlinePlayer.transform.position = playerSpawnPoint;

            EnemySpawnManager.GetInstance.StartEnemySpawnerPooling();
        }
    }

    public void GameEnd()
    {
        EnemySpawnManager.GetInstance.StopEnemySpawnerPooling();

        if (isSingleplay)
        {

            SingleplayPresenter.GetInstance.UpdateGameResultWhenEnd();

            Dispose();
        }
        else
        {
            SceneController.GetInstance.GoToScene("Lobby").Forget();
        }
    }
}