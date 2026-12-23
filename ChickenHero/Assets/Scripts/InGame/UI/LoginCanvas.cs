using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Cysharp.Threading.Tasks;
using System;
using UnityEngine.EventSystems;
using System.Threading;

public class LoginCanvas : MonoBehaviour
{
    private async void Awake()
    {
        await GameServer.GetInstance.LoginToDevice();
    }

    public void LoginToStart()
    {
        UserInfoSetting();
        SceneController.GetInstance.GoToScene("Lobby").Forget();
    }

    private void UserInfoSetting()
    {
        DataManager.GetInstance.Name = "Player_Hero";
        DataManager.GetInstance.Gold = 5000;
        DataManager.GetInstance.Power = 10;
        DataManager.GetInstance.UpgradeLevel = 1;
    }
}
