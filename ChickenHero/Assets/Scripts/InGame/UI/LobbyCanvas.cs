using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Packet.GameServer;
using UnityEngine.UI;
using System.Threading.Tasks;
using System;
using UnityEngine.EventSystems;
using HughUI;
using HughUtility.Observer;
using Cysharp.Threading.Tasks;

public class LobbyCanvas : MonoBehaviour, IPointerDownHandler, LobbyObserver
{
    [SerializeField] private TMP_Text nameTxt;
    [SerializeField] private TMP_Text goldTxt;
    [SerializeField] private TMP_Text powerTxt;

    [SerializeField] private List<GameObject> PanelList;

    private Dictionary<UIType, GameObject> PanelDictionary = new Dictionary<UIType, GameObject>();
    private Queue<GameObject> PanelActiveQueue = new Queue<GameObject>();

    [SerializeField] private Button singlePlayBtn;
    [SerializeField] private Button multiPlayBtn;

    [SerializeField] private GameObject ServerConnectCheckPanel;

    private void Awake()
    {
    }
    private void Start()
    {
        InitaDictionary();
        LoadUserInfoDisplay();

        singlePlayBtn.onClick.AddListener(GoToSinglePlay);
        multiPlayBtn.onClick.AddListener(GoToMultiPlay);
    }

    private void LoadUserInfoDisplay()
    {
        nameTxt.text = DataManager.GetInstance.Name.ToString();
        goldTxt.text = "G: " + DataManager.GetInstance.Gold.ToString();
        powerTxt.text = "P: " + DataManager.GetInstance.Power.ToString();
    }

    #region Panel Open하는 Button관련 함수들
    public void ShopPanelOpen()
    {
        OpenPanel(UIType.ShopPanel);
    }

    public void InventoryPanelOpen()
    {
        OpenPanel(UIType.InventoryPanel);
    }

    public void PlayModePanelOpen()
    {
        OpenPanel(UIType.PlayModePanel);
    }

    public void OptionPanelOpen()
    {
        OpenPanel(UIType.OptionPanel);
    }
    #endregion

    #region Panel내 Button 기능 함수들
    public void GoToMultiPlay()
    {
        if (GameServer.GetInstance.GetIsServerConnect())
        {
            GameManager.GetInstance.isSingleplay = false;
            SceneController.GetInstance.GoToScene("MultiPlay").Forget();
        }
        else
        {
            LoginCheckPanelUpdate().Forget();
        }
    }
    private async UniTaskVoid LoginCheckPanelUpdate()
    {
        ServerConnectCheckPanel.SetActive(true);
        await UniTask.Delay(TimeSpan.FromSeconds(1.0f), cancellationToken: this.GetCancellationTokenOnDestroy());
        ServerConnectCheckPanel.SetActive(false);
    }

    public void GoToSinglePlay()
    {
        GameManager.GetInstance.isSingleplay = true;
        SceneController.GetInstance.GoToScene("SinglePlay").Forget();
    }

    public void SaveUserInfo()
    {
        string name = nameTxt.text;

        if (GameServer.GetInstance.GetIsServerConnect())
        {
            GameServer.GetInstance.SaveUserInfoServer(name);
        }
    }

    public void ClearUserInfo()
    {
        DataManager.GetInstance.ClearAllUserInfo();
        SceneController.GetInstance.GoToScene("Login").Forget();
    }
    #endregion

    #region Always Panel컨트롤 함수들
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.pointerEnter.gameObject.CompareTag("AlwaysPanel"))
        {
            OpenPanel(UIType.NonePanel);
        }
    }

    public void InitaDictionary()
    {
        foreach (GameObject panel in PanelList)
        {
            switch (panel.gameObject.name)
            {
                case "Inventory Panel":
                    PanelDictionary.Add(UIType.InventoryPanel, panel);
                    break;
                case "PlayMode Panel":
                    PanelDictionary.Add(UIType.PlayModePanel, panel);
                    break;
                case "Option Panel":
                    PanelDictionary.Add(UIType.OptionPanel, panel);
                    break;
                case "Shop Panel":
                    PanelDictionary.Add(UIType.ShopPanel, panel);
                    break;
            }

            if (panel.activeSelf)
            {
                panel.SetActive(false);
            }
        }
    }

    public void OpenPanel(UIType type)
    {
        if (type == UIType.NonePanel)
        {
            if (PanelActiveQueue.Count > 0)
            {
                foreach (var panel in PanelActiveQueue)
                {
                    panel.gameObject.SetActive(false);
                }
                PanelActiveQueue.Clear();
            }
        }

        if (PanelDictionary.TryGetValue(type, out GameObject obj) && type != UIType.NonePanel)
        {
            if (PanelActiveQueue.Contains(obj))
            {
                obj.SetActive(false);
                PanelActiveQueue.Clear();
            }
            else
            {
                if (PanelActiveQueue.Count > 0)
                {
                    var removeObj = PanelActiveQueue.Peek();
                    removeObj.SetActive(false);
                    PanelActiveQueue.Dequeue();
                }

                PanelActiveQueue.Enqueue(obj);
                obj.SetActive(true);
            }
        }
    }

    #endregion

    #region Observer Pattern - PowerCardObserver interface 구현
    public void UpdateOpenPowerCard(PowerCardData cardData)
    {
        switch (cardData.powerCardName)
        {
            case "F":
                DataManager.GetInstance.Power = cardData.cardPower;
                break;
            default:
                DataManager.GetInstance.Power += cardData.cardPower;
                break;
        }
        LoadUserInfoDisplay();
    }

    public void UpdatePowerUp()
    {
        LoadUserInfoDisplay();
    }
    #endregion
}
