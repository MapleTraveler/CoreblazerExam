using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// 游戏 UI 总管理器
    /// 控制所有 Overlay 面板的显示/隐藏和按钮逻辑
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        [Header("面板引用")]
        [SerializeField] private CanvasGroup titlePanel;
        [SerializeField] private CanvasGroup tutorialPanel;
        [SerializeField] private CanvasGroup pausePanel;
        [SerializeField] private CanvasGroup resultPanel;
        
        [Header("结果面板内容")]
        [SerializeField] private GameObject winContainer;
        [SerializeField] private GameObject loseContainer;
        
        [Header("标题面板按钮")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        
        [Header("InGame 按钮")]
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button homeButton;
        
        [Header("教学面板按钮")]
        [SerializeField] private Button tutorialCloseButton;
        
        [Header("暂停面板按钮")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseToTitleButton;
        
        [Header("结果面板按钮")]
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button resultToTitleButton;
        
        [Header("依赖")]
        [SerializeField] private GameManager gameManager;
        
        private void Start()
        {
            // 绑定所有按钮
            BindButtons();
            
            // 初始状态：隐藏所有 Overlay
            HideAllOverlays();
            
            // 监听游戏状态变化
            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleGameStateChanged;
                
                // 主动同步当前状态（因为 Initialize 可能在 Start 之前执行）
                SyncCurrentState(gameManager.CurrentState);
            }
        }
        
        /// <summary>
        /// 同步当前状态的 UI 显示
        /// </summary>
        private void SyncCurrentState(GameManager.GameState state)
        {
            Debug.Log($"[GameUIManager] 同步当前状态: {state}");
            
            switch (state)
            {
                case GameManager.GameState.Title:
                    ShowTitlePanel();
                    break;
                case GameManager.GameState.Battle:
                    // 战斗中不显示 Overlay
                    break;
                case GameManager.GameState.Win:
                    ShowResultPanel(true);
                    break;
                case GameManager.GameState.Lose:
                    ShowResultPanel(false);
                    break;
            }
        }
        
        private void BindButtons()
        {
            // 标题面板
            if (startButton != null)
                startButton.onClick.AddListener(OnStartClicked);
            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);
            
            // InGame
            if (tutorialButton != null)
                tutorialButton.onClick.AddListener(OnTutorialClicked);
            if (homeButton != null)
                homeButton.onClick.AddListener(OnHomeClicked);
            
            // 教学面板
            if (tutorialCloseButton != null)
                tutorialCloseButton.onClick.AddListener(OnTutorialCloseClicked);
            
            // 暂停面板
            if (resumeButton != null)
                resumeButton.onClick.AddListener(OnResumeClicked);
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(OnRestartClicked);
            if (pauseToTitleButton != null)
                pauseToTitleButton.onClick.AddListener(OnToTitleClicked);
            
            // 结果面板
            if (playAgainButton != null)
                playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            if (resultToTitleButton != null)
                resultToTitleButton.onClick.AddListener(OnToTitleClicked);
        }
        
        #region 面板控制
        
        private void HideAllOverlays()
        {
            SetPanelActive(titlePanel, false);
            SetPanelActive(tutorialPanel, false);
            SetPanelActive(pausePanel, false);
            SetPanelActive(resultPanel, false);
        }
        
        private void SetPanelActive(CanvasGroup panel, bool active)
        {
            if (panel == null) return;
            
            panel.alpha = active ? 1f : 0f;
            panel.interactable = active;
            panel.blocksRaycasts = active;
        }
        
        private void ShowTitlePanel()
        {
            HideAllOverlays();
            SetPanelActive(titlePanel, true);
        }
        
        private void ShowResultPanel(bool isWin)
        {
            HideAllOverlays();
            SetPanelActive(resultPanel, true);
            
            // 控制胜利/失败容器显示
            if (winContainer != null)
                winContainer.SetActive(isWin);
            if (loseContainer != null)
                loseContainer.SetActive(!isWin);
        }
        
        #endregion
        
        #region 游戏状态响应
        
        private void HandleGameStateChanged(GameManager.GameState oldState, GameManager.GameState newState)
        {
            // 切换状态时先隐藏所有 Overlay（教学和暂停除外，它们是独立的）
            SetPanelActive(titlePanel, false);
            SetPanelActive(resultPanel, false);
            
            switch (newState)
            {
                case GameManager.GameState.Title:
                    ShowTitlePanel();
                    // 确保关闭暂停和教学
                    SetPanelActive(pausePanel, false);
                    SetPanelActive(tutorialPanel, false);
                    Time.timeScale = 1f;
                    break;
                    
                case GameManager.GameState.Battle:
                    // 战斗中不显示 Overlay
                    SetPanelActive(pausePanel, false);
                    SetPanelActive(tutorialPanel, false);
                    Time.timeScale = 1f;
                    break;
                    
                case GameManager.GameState.Win:
                    ShowResultPanel(true);
                    break;
                    
                case GameManager.GameState.Lose:
                    ShowResultPanel(false);
                    break;
            }
        }
        
        #endregion
        
        #region 按钮回调
        
        // === 标题面板 ===
        private void OnStartClicked()
        {
            Debug.Log("[GameUIManager] 开始按钮被点击");
            if (gameManager != null)
            {
                Debug.Log("[GameUIManager] 调用 gameManager.StartGame()");
                gameManager.StartGame();
            }
            else
            {
                Debug.LogError("[GameUIManager] gameManager 为空！请在 Inspector 中赋值");
            }
        }
        
        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        
        // === InGame ===
        private void OnTutorialClicked()
        {
            SetPanelActive(tutorialPanel, true);
            Time.timeScale = 0f; // 暂停游戏
        }
        
        private void OnHomeClicked()
        {
            SetPanelActive(pausePanel, true);
            Time.timeScale = 0f; // 暂停游戏
        }
        
        // === 教学面板 ===
        private void OnTutorialCloseClicked()
        {
            SetPanelActive(tutorialPanel, false);
            
            // 如果暂停面板没开，恢复时间
            if (pausePanel == null || pausePanel.alpha < 0.5f)
            {
                Time.timeScale = 1f;
            }
        }
        
        // === 暂停面板 ===
        private void OnResumeClicked()
        {
            SetPanelActive(pausePanel, false);
            Time.timeScale = 1f;
        }
        
        private void OnRestartClicked()
        {
            SetPanelActive(pausePanel, false);
            Time.timeScale = 1f;
            gameManager?.RestartBattle();
        }
        
        private void OnToTitleClicked()
        {
            SetPanelActive(pausePanel, false);
            Time.timeScale = 1f;
            gameManager?.ReturnToTitle();
        }
        
        // === 结果面板 ===
        private void OnPlayAgainClicked()
        {
            gameManager?.RestartBattle();
        }
        
        #endregion
        
        private void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleGameStateChanged;
            }
            
            // 确保时间恢复
            Time.timeScale = 1f;
        }
    }
}

