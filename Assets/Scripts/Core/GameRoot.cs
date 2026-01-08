using UnityEngine;

namespace Core
{
    /// <summary>
    /// 游戏根节点，管理全局生命周期
    /// 负责初始化所有Manager，不参与具体游戏逻辑
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }
    
        [Header("Managers")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AudioManager audioManager;
    
        // 全局访问点
        public GameManager Game => gameManager;
        public AudioManager Audio => audioManager;
    
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
        
            Instance = this;
            DontDestroyOnLoad(gameObject);
        
            InitializeManagers();
        }
    
    private void InitializeManagers()
    {
        // 按依赖顺序初始化
        if (audioManager == null)
        {
#if UNITY_EDITOR
            Debug.LogWarning("[GameRoot] AudioManager 未在 Inspector 中赋值！");
#endif
        }
        else
        {
            audioManager.Initialize();
        }
        
        if (gameManager == null)
        {
#if UNITY_EDITOR
            Debug.LogWarning("[GameRoot] GameManager 未在 Inspector 中赋值！");
#endif
        }
        else
        {
            gameManager.Initialize();
        }
    }
    
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
