using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class TitleManager : MonoBehaviour
{
    // ===== フィールド =====
    [SerializeField] private Button _startButton;

    [Header("チュートリアル確認ポップアップ")]
    [SerializeField] private GameObject _tutorialDialogPanel;
    [SerializeField] private Button _tutorialYesButton;
    [SerializeField] private Button _tutorialNoButton;

    // ===== Unityメッセージ =====
    private void Start()
    {
        if (_startButton != null) _startButton.onClick.AddListener(OnStartClicked);

        if (_tutorialDialogPanel != null) _tutorialDialogPanel.SetActive(false);
        if (_tutorialYesButton != null) _tutorialYesButton.onClick.AddListener(() => OnTutorialChoice(true));
        if (_tutorialNoButton != null) _tutorialNoButton.onClick.AddListener(() => OnTutorialChoice(false));

        // BGMやSEの再生
        if (SoundManager.Instance != null) SoundManager.Instance.StopBGM();
    }

    // ===== メソッド =====
    private void OnStartClicked()
    {
        if (_tutorialDialogPanel != null)
            _tutorialDialogPanel.SetActive(true);
    }

    private void OnTutorialChoice(bool startTutorial)
    {
        if (_startButton != null) _startButton.interactable = false;
        if (_tutorialDialogPanel != null) _tutorialDialogPanel.SetActive(false);

        // ゲームデータを初期化
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.InitializeNewGameData();
            GameDataManager.Instance.IsTutorialEnabled = startTutorial;
            GameDataManager.Instance.HasCompletedCheatTutorial = !startTutorial;
        }

        // オープニングへ移動
        DialogController.CurrentTiming = DialogTiming.Opning;
        SceneManager.LoadScene("Scene_Dialog");
    }
}
