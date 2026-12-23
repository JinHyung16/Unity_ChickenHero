using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HughGeneric;
using HughUtility;

public class DataManager : Singleton<DataManager>
{
    private void Start()
    {
        ReadShopCSVData();
        ReadEndGameRuleCSVData();
    }

    #region PlayerPrefs Save Data Property
    private string userName = string.Empty;
    private string localDataKey = "chickenhero";
    public string Name
    {
        get
        {
            return PlayerPrefs.GetString(localDataKey);
        }
        set
        {
            userName = value;
            PlayerPrefs.SetString(localDataKey, userName);
        }
    }

    public int Gold
    {
        get
        {
            return PlayerPrefs.GetInt(localDataKey + "Gold");
        }
        set
        {
            PlayerPrefs.SetInt(localDataKey + "Gold", value);
        }
    }

    public int Power
    {
        get
        {
            return PlayerPrefs.GetInt(localDataKey + "Power");
        }
        set
        {
            PlayerPrefs.SetInt(localDataKey + "Power", value);
        }
    }

    public int UpgradeLevel
    {
        get
        {
            return PlayerPrefs.GetInt(localDataKey + "UpgradeLevel");
        }
        set
        {
            PlayerPrefs.SetInt(localDataKey + "UpgradeLevel", value);
        }
    }

    private void PlayerPrefsClear()
    {
        var name = PlayerPrefs.GetString(Name);
        PlayerPrefs.DeleteKey(name);
        PlayerPrefs.DeleteKey(name + "Gold");
        PlayerPrefs.DeleteKey(name + "Power");
        PlayerPrefs.DeleteKey(name + "UpgradeLevel");
    }
    #endregion

    #region PlayerPrefs Control Function
    public void ClearAllUserInfo()
    {
        if (GameServer.GetInstance.GetIsServerConnect())
        {
            GameServer.GetInstance.RemoveUserInfoServer(GameServer.GetInstance.userid);
        }

        PlayerPrefsClear();
#if UNITY_EDITOR
        Debug.Log("<color=black><br> Delete All User Info PlayerPrefs </br></color>");
#endif
    }

    public bool CheckForUserInfo(string name)
    {
        if (string.IsNullOrEmpty(PlayerPrefs.GetString(name)))
        {
            return false;
        }
        else
        {
            return true;
        }
    }
    #endregion

    #region CSV Shop Data Contorller Functions

    public int PickCost { get; private set; }

    private Dictionary<string, int> UpgradeCostDictionary = new Dictionary<string, int>();
    
    private void ReadShopCSVData()
    {
        string shopFile = "CSVData/ShopData";
        List<Dictionary<string, string>> csvDataList = CSVReader.ReadFile(shopFile);

        for (int i = 0; i < csvDataList.Count; i++)
        {
            string level = csvDataList[i]["UpgradeLevel"].ToString();
            int cost = int.Parse(csvDataList[i]["UpgradeCost"].ToString(), System.Globalization.NumberStyles.Integer);
            int pickGold = int.Parse(csvDataList[i]["PickCost"].ToString(), System.Globalization.NumberStyles.Integer);
            if (pickGold != 0)
            {
                PickCost = pickGold;
            }
            UpgradeCostDictionary.Add(level, cost);
        }
    }

    public int GetUpgradeCost(string level)
    {
        int upgradeCost = UpgradeCostDictionary["1"];
        switch (int.Parse(level) / 10)
        {
            case 0:
                upgradeCost = UpgradeCostDictionary["1"];
                break;
            case 1:
                upgradeCost = UpgradeCostDictionary["11"];
                break;
            case 2:
                upgradeCost = UpgradeCostDictionary["21"];
                break;
            case 3:
                upgradeCost = UpgradeCostDictionary["31"];
                break;
            case 4:
                upgradeCost = UpgradeCostDictionary["41"];
                break;
            case 5:
                upgradeCost = UpgradeCostDictionary["51"];
                break;
            case 6:
                upgradeCost = UpgradeCostDictionary["61"];
                break;
            case 7:
                upgradeCost = UpgradeCostDictionary["71"];
                break;
            case 8:
                upgradeCost = UpgradeCostDictionary["81"];
                break;
            case 9:
                upgradeCost = UpgradeCostDictionary["91"];
                break;
            case 10:
                upgradeCost = UpgradeCostDictionary["101"];
                break;

        }

        return upgradeCost;
    }
    #endregion

    #region CSV End Rule Data Controller Functions;
    private Dictionary<int, int> EndGameRuleDictionary = new Dictionary<int, int>();

    public int isEndStageNum { get; private set; } = 0;
    private int endGameRuleEnemyCnt;
    private void ReadEndGameRuleCSVData()
    {
        string endGameRuleFile = "CSVData/EndGameRuleData";
        List<Dictionary<string, string>> csvDataList = CSVReader.ReadFile(endGameRuleFile);

        for (int i = 0; i < csvDataList.Count; i++)
        {
            int stage = int.Parse(csvDataList[i]["Stage"].ToString(), System.Globalization.NumberStyles.Integer);
            int endRuleCnt = int.Parse(csvDataList[i]["EndRule"].ToString(), System.Globalization.NumberStyles.Integer);
            int endStage = int.Parse(csvDataList[i]["EndStage"].ToString(), System.Globalization.NumberStyles.Integer);
            if (endStage == 1)
            {
                isEndStageNum = stage;
            }
            EndGameRuleDictionary.Add(stage, endRuleCnt);
        }
    }

    public int GetEndGameRuleEnemyCount(int curStage)
    {
        endGameRuleEnemyCnt = EndGameRuleDictionary[curStage];
        return endGameRuleEnemyCnt;
    }
    #endregion
}
