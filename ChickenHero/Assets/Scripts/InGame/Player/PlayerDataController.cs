using HughUtility.Observer;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class PlayerDataController : MonoBehaviour
{
    [SerializeField] private ChickenData chickenData;

    public PlayerDieEvent playerDieEvent;

    private SpriteRenderer spriteRenderer;
    private int playerHP;

    private void OnEnable()
    {
        InitChickenData();
    }

    private void Start()
    {
        if (GameManager.GetInstance.isSingleplay)
        {
            SingleplayPresenter.GetInstance.playerHP = this.playerHP;
            SingleplayPresenter.GetInstance.InitSinglePlayStart();
        }
        else
        {
            MultiplayPresenter.GetInstance.PlayerHP = this.playerHP;
            MultiplayPresenter.GetInstance.InitSinglePlayStart();
        }

        if (playerDieEvent == null)
        {
            playerDieEvent = new PlayerDieEvent();
        }
    }

    public void Died()
    {
        playerDieEvent.Invoke(gameObject);
    }


    private void InitChickenData()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = chickenData.playerSprite;

        playerHP = chickenData.chickenHP;
    }
}
