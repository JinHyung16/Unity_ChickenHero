using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using HughUtility.Observer;

public class ShopPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text upgradePowerLevelTxt;
    [SerializeField] private TMP_Text goldTxt;

    [SerializeField] private int upgradePowerLevel = 1;
    [SerializeField] private int upgradeGold = 0;

    private int ownUpgradePower;

    private void OnEnable()
    {
        InitShopPanel();
        InitObserver(true);
    }

    private void OnDisable()
    {
        InitObserver(false);
    }

    private void InitShopPanel()
    {
        ownUpgradePower = DataManager.GetInstance.UpgradeLevel;
        upgradeGold = DataManager.GetInstance.GetUpgradeCost(DataManager.GetInstance.UpgradeLevel.ToString());
    }

    public void PowerUp()
    {
        if (upgradeGold <= DataManager.GetInstance.Gold)
        {
            upgradePowerLevel++;
            DataManager.GetInstance.UpgradeLevel += 1;

            DataManager.GetInstance.Power += 1;
            upgradeGold = DataManager.GetInstance.GetUpgradeCost(DataManager.GetInstance.UpgradeLevel.ToString());
            DataManager.GetInstance.Gold -= upgradeGold;
            DisplayUpdate();
            NotifyObservers(LobbyNotifyType.UpgradePower);
        }
    }

    private void DisplayUpdate()
    {
        upgradePowerLevelTxt.text = upgradePowerLevel.ToString();
        goldTxt.text = upgradeGold.ToString() + "G";
    }

    public void SetUpgradeLevel(string cardName)
    {
        switch (cardName)
        {
            case "F":
                upgradePowerLevel = 1;
                break;
            default:
                break;
        }
        DisplayUpdate();
    }

    #region Observer Pattern - ISubject interface 구현

    [SerializeField] private LobbyCanvas LobbyCanvasObserver;
    private List<LobbyObserver> ObserverList = new List<LobbyObserver>();

    private void InitObserver(bool register)
    {
        if (register)
        {
            RegisterObserver(LobbyCanvasObserver);
        }
        else
        {
            RemoveObserver(LobbyCanvasObserver);
        }
    }


    public void RegisterObserver(LobbyObserver observer)
    {
        this.ObserverList.Add(observer);
    }

    public void RemoveObserver(LobbyObserver observer)
    {
        this.ObserverList.Remove(observer);
    }

    public void NotifyObservers(LobbyNotifyType lobbyNotifyType)
    {
        if (lobbyNotifyType == LobbyNotifyType.UpgradePower)
        {
            foreach (var observer in ObserverList)
            {
                observer.UpdatePowerUp();
            }
        }
    }
    #endregion
}
