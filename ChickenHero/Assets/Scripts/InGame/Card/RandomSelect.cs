using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HughUtility.Observer;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;
using System;

public class RandomSelect : MonoBehaviour, LobbySubject
{
    [SerializeField] private ShopPanel ShopPanelScript;

    [SerializeField] private Button radomPickBtn;
    [SerializeField] private TMP_Text randomPickTxt;

    [SerializeField] private List<PowerCardData> PowerCardDataList = new List<PowerCardData>();

    private int powerCardDataWeightedTotal;

    [SerializeField] private GameObject powerCard;

    private Dictionary<string, GameObject> PowerCardDictionary = new Dictionary<string, GameObject>();

    private PowerCardData powerCardData;

    private int pickCost = 0;

    private void OnEnable()
    {
        InitRandomSelect();
        InitObserver(true);
    }

    private void OnDisable()
    {
        ResetRandomSelect();
        InitObserver(false);
    }

    private void InitRandomSelect()
    {
        foreach (var card in PowerCardDataList)
        {
            powerCardDataWeightedTotal += card.cardWeighted;
        }

        pickCost = DataManager.GetInstance.PickCost;

        radomPickBtn.onClick.AddListener(RandomCardOpen);
    }

    private void ResetRandomSelect()
    {
        foreach (var temp in PowerCardDictionary.Values)
        {
            Destroy(temp);
        }
        PowerCardDictionary.Clear();

        powerCardDataWeightedTotal = 0;
        radomPickBtn.onClick.RemoveListener(RandomCardOpen);
    }

    private PowerCardData RandomPowerCard()
    {
        int weighted = 0;
        int selectTotalWeight = 0;

        selectTotalWeight = Mathf.RoundToInt(powerCardDataWeightedTotal * UnityEngine.Random.Range(0.0f, 1.0f));

        foreach (var card in PowerCardDataList)
        {
            weighted += card.cardWeighted;
            if (selectTotalWeight <= weighted)
            {
                return card;
            }
        }

        return null;
    }

    public void RandomCardOpen()
    {
        if (pickCost <= DataManager.GetInstance.Gold)
        {
            powerCardData = RandomPowerCard();
            string name = powerCardData.powerCardName;

            if (!PowerCardDictionary.ContainsKey(name) || PowerCardDictionary.Count <= 0)
            {
                PowerCardDictionary.Add(name, Instantiate(powerCard, null));
            }

            if (PowerCardDictionary.TryGetValue(name, out GameObject obj))
            {
                obj.GetComponent<PowerCard>().SetPowerCard(powerCardData);
                obj.SetActive(true);
            }

            DataManager.GetInstance.Gold -= pickCost;
            ShopPanelScript.SetUpgradeLevel(name);
            NotifyObservers(LobbyNotifyType.OpenCard);
        }
        else
        {
            DisplayPowerCardPickable().Forget();
        }
    }

    private async UniTaskVoid DisplayPowerCardPickable()
    {
        DisplaPickable(false);
        await UniTask.Delay(TimeSpan.FromSeconds(0.5f), cancellationToken: this.GetCancellationTokenOnDestroy());
        DisplaPickable(true);
    }

    private void DisplaPickable(bool pickable)
    {
        if (pickable)
        {
            randomPickTxt.text = "파워 뽑기\n" + pickCost;
            radomPickBtn.interactable = true;
        }
        else
        {
            randomPickTxt.text = "골드가 부족합니다";
            radomPickBtn.interactable = false;
        }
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
        if (lobbyNotifyType == LobbyNotifyType.OpenCard)
        {
            foreach (var observer in ObserverList)
            {
                observer.UpdateOpenPowerCard(powerCardData);
            }
        }
    }
    #endregion
}
