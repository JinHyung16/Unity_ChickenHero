using UnityEngine.SceneManagement;
using HughGeneric;
using Cysharp.Threading.Tasks;
using UnityEngine;
using DG.Tweening;
using TMPro;
using System;

sealed class SceneController : Singleton<SceneController>
{
    [SerializeField] private GameObject loadingCanvasObj;
    private Canvas loadingCanvas;
    private CanvasGroup loadingCanvasGroup;

    [SerializeField] private TMP_Text loadingGaugeTxt;

    private float minLoadDuration = 4.0f;

    private float loadRatio;

    private float fakeLoadTime;
    private float fakeLoadRatio;

    private void Start()
    {
        loadingCanvas = loadingCanvasObj.GetComponent<Canvas>();
        loadingCanvasGroup = loadingCanvasObj.GetComponent<CanvasGroup>();
        loadingCanvasGroup.alpha = 1.0f;

        loadingCanvas.enabled = false;
    }

    public async UniTaskVoid GoToScene(string sceneName)
    {
        loadingCanvas.enabled = true;

        AsyncOperation loadSceneAsync = SceneManager.LoadSceneAsync(sceneName);
        if (loadSceneAsync == null)
        {
            return;
        }

        loadSceneAsync.allowSceneActivation = false;
        while (!loadSceneAsync.isDone)
        {
            fakeLoadTime += Time.deltaTime;
            fakeLoadRatio = fakeLoadTime / minLoadDuration;
            loadRatio = Mathf.Min(loadSceneAsync.progress + 0.1f, fakeLoadRatio);

            loadingGaugeTxt.text = (loadRatio * 100).ToString("F0") + "%";
            
            if (loadRatio >= 1.0f)
            {
                loadingCanvasGroup.DOFade(1, 1.0f);
                loadingCanvasObj.SetActive(false);
                break;
            }

            await UniTask.Yield();
        }

        loadSceneAsync.allowSceneActivation = true;
    }

}
