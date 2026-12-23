using UnityEngine;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using TMPro;

public class GooglePlayLogin : MonoBehaviour
{
    [SerializeField] private TMP_Text loginText;

    private void Start()
    {
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.Authenticate(OnSignIn);
    }

    public void GooglePlayGamesLogin()
    {
        if (PlayGamesPlatform.Instance.IsAuthenticated())
            OnSignIn(SignInStatus.Success);
        else
            PlayGamesPlatform.Instance.ManuallyAuthenticate(OnSignIn);
    }

    private void OnSignIn(SignInStatus status)
    {
        loginText.text = status == SignInStatus.Success
            ? "성공! \n안녕하세요 " + PlayGamesPlatform.Instance.GetUserDisplayName()
            : "구글 로그인 인증 실패! \r\n(로그인 없이 게임 시작 가능합니다.)";
    }
}
