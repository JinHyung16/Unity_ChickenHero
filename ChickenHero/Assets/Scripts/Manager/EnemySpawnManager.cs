using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using HughGeneric;

public class EnemySpawnManager : Singleton<EnemySpawnManager>
{
    [SerializeField] private float xPosRight;
    [SerializeField] private float xPosLeft;
    [SerializeField] private float yPosUp;
    [SerializeField] private float yPosDown;

    [SerializeField] private GameObject enemyPrefab;
    private IObjectPool<Enemy> enemyPool;

    private CancellationTokenSource tokenSource;

    private bool isSpawnStart = false;

    private void Start()
    {
        InitEnemySpawnManager();
    }

    private void InitEnemySpawnManager()
    {
        xPosRight = 2.0f;
        xPosLeft = -2.0f;
        yPosUp = 3.0f;
        yPosDown = -3.0f;

        if (tokenSource != null)
        {
            tokenSource.Dispose();
        }
        tokenSource = new CancellationTokenSource();

        enemyPool = new ObjectPool<Enemy>(CreateEnemy, OnGetEnemy, OnReleaseEnemy, OnDestroyEnemy, maxSize: 10);
    }

    public void StartEnemySpawnerPooling()
    {
        isSpawnStart = true;

        if (tokenSource != null)
        {
            tokenSource.Dispose();
        }
        tokenSource = new CancellationTokenSource();

        EnemySpawn().Forget();
    }

    public void StopEnemySpawnerPooling()
    {
        isSpawnStart = false;
        tokenSource.Cancel();
    }

    private async UniTaskVoid EnemySpawn()
    {
        while (isSpawnStart)
        {
            var posX = UnityEngine.Random.Range(xPosLeft, xPosRight);
            var posY = UnityEngine.Random.Range(yPosUp, yPosDown);
            Vector2 posVec = new(posX, posY);

            var enemy = enemyPool.Get();
            enemy.transform.position = posVec;

            float spawnTime = UnityEngine.Random.Range(0.5f, 8.0f);
            await UniTask.Delay(TimeSpan.FromSeconds(spawnTime), cancellationToken: tokenSource.Token);
        }
    }

    #region Object Pool Function
    private Enemy CreateEnemy()
    {
        Enemy enemy = Instantiate(enemyPrefab).GetComponent<Enemy>();
        enemy.SetManagePool(enemyPool);
        return enemy;
    }

    private void OnGetEnemy(Enemy enemy)
    {
        enemy.gameObject.SetActive(true);
    }

    private void OnReleaseEnemy(Enemy enemy)
    {
        enemy.gameObject.SetActive(false);
    }

    private void OnDestroyEnemy(Enemy enemy)
    {
        Destroy(enemy.gameObject);
    }
    #endregion
}
