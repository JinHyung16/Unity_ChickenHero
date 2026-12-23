using System.Collections;
using UnityEngine;
using UnityEngine.Pool;
using System;
using Cysharp.Threading.Tasks;
using System.Threading;

public class Enemy : MonoBehaviour
{
    [SerializeField] private Animator anim;

    [SerializeField] private Rigidbody2D rigid2D;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private Vector2 direction;
    [SerializeField] private float moveSpeed;

    private IObjectPool<Enemy> ManageEnemyPool;
    private bool isPoolRelease = false;

    private int enemyHP;

    private CancellationTokenSource tokenSource;

    private void OnEnable()
    {
        if (tokenSource != null)
        {
            tokenSource.Dispose();
        }
        tokenSource = new CancellationTokenSource();

        spriteRenderer.sortingOrder = -2;

        moveSpeed = 4.0f;

        AutoDespawnEnemy().Forget();
        TinkMoveDirection().Forget();

        enemyHP = 100;

        isPoolRelease = false;
    }

    private void OnDisable()
    {
        tokenSource.Cancel();
    }

    private void OnDestroy()
    {
        tokenSource.Cancel();
        tokenSource.Dispose();
    }

    private void FixedUpdate()
    {
        EnemyAutoMovement();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("CollisionObj"))
        {
            switch (collision.gameObject.name)
            {
                case "Top Collision":
                    direction.y *= -1;
                    break;
                case "Bottom Collision":
                    direction.y *= -1;
                    break;
                case "Right Collision":
                    direction.x *= -1;
                    break;
                case "Left Collision":
                    direction.x *= -1;
                    break;
            }
        }

        if (collision.gameObject.CompareTag("Egg"))
        {
            anim.SetTrigger("IsHurt");
            DamagedToEgg(DataManager.GetInstance.Power);
        }
    }


    private void DamagedToEgg(int damage)
    {
        this.enemyHP -= damage;
        if (enemyHP <= 0)
        {
            if (GameManager.GetInstance.isSingleplay)
            {
                SingleplayPresenter.GetInstance.UpdateEnemyDown();
                SingleplayPresenter.GetInstance.UpdateScoreInSingleplay();
            }
            else
            {
                MultiplayPresenter.GetInstance.UpdateLocalScoreInMultiplay();
            }

            DestroyEnemy();
        }
    }

    private async UniTaskVoid AutoDespawnEnemy()
    {
        await UniTask.Delay(TimeSpan.FromSeconds(15.0f), cancellationToken: tokenSource.Token);
        if (GameManager.GetInstance.isSingleplay)
        {
            SingleplayPresenter.GetInstance.UpdateHPInSingleplay(10);
        }
        else
        {
            MultiplayPresenter.GetInstance.UpdateHPInMultiplay(10);
        }
        DestroyEnemy();
    }

    private void EnemyAutoMovement()
    {
        rigid2D.linearVelocity = direction * moveSpeed;
    }

    private async UniTaskVoid TinkMoveDirection()
    {
        while (true)
        {
            float x = UnityEngine.Random.Range(-1.0f, 1.0f);
            float y = UnityEngine.Random.Range(-1.0f, 1.0f);

            direction = new Vector2(x, y);
            await UniTask.Delay(TimeSpan.FromSeconds(3), cancellationToken: tokenSource.Token);
        }
    }

    #region Object Pool Function
    public void SetManagePool(IObjectPool<Enemy> pool)
    {
        ManageEnemyPool = pool;
    }

    private void DestroyEnemy()
    {
        if (!isPoolRelease)
        {
            ManageEnemyPool.Release(this);
            isPoolRelease = true;
        }
    }
    #endregion
}
