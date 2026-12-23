using UnityEngine;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using TMPro;

public class GooglePlayLogin : MonoBehaviour
{
    [SerializeField] private TMP_Text loginText;

    //시작하자마자 자동 GPGS 인증 진행
    private void Start()
    {
        PlayGamesPlatform.Activate();
        PlayGamesPlatform.Instance.Authenticate(OnSignIn);
    }

    //로그인 버튼에 연결할 수동 로그인 (자동 로그인이 실패했을 때)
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
