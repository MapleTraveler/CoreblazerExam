using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI
{
    /// <summary>
    /// 角色 UI 控制器（World Space）
    /// 控制单个角色的 HP 条、数值、意图显示
    /// </summary>
    public class CharacterUIController : MonoBehaviour
    {
        [Header("HP 显示")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private TextMeshProUGUI hpText;
        
        [Header("意图显示（仅敌人需要）")]
        [SerializeField] private GameObject intentPanel;
        [SerializeField] private Image intentIcon;
        [SerializeField] private TextMeshProUGUI intentDamageText;
        [SerializeField] private TextMeshProUGUI intentHitCountText;
        
        [Header("动画配置")]
        [SerializeField] private float hpAnimSpeed = 3f;
        [SerializeField] private Color damageFlashColor = Color.red;
        [SerializeField] private float flashDuration = 0.1f;
        
        // 内部状态
        private float _currentDisplayHP = 1f;
        private float _targetHP = 1f;
        private int _maxHP;
        private int _currentHP;
        private Coroutine _hpAnimCoroutine;
        private Color _originalFillColor;
        
        private void Awake()
        {
            if (hpFillImage != null)
            {
                _originalFillColor = hpFillImage.color;
            }
            
            // 默认隐藏意图
            if (intentPanel != null)
            {
                intentPanel.SetActive(false);
            }
        }
        
        #region HP 控制
        
        /// <summary>
        /// 初始化 HP 显示
        /// </summary>
        public void InitHP(int maxHP, int currentHP)
        {
            _maxHP = maxHP;
            _currentHP = currentHP;
            _currentDisplayHP = (float)currentHP / maxHP;
            _targetHP = _currentDisplayHP;
            
            UpdateHPImmediate();
        }
        
        /// <summary>
        /// 设置 HP（带动画）
        /// </summary>
        public void SetHP(int currentHP, bool animate = true)
        {
            int previousHP = _currentHP;
            _currentHP = currentHP;
            _targetHP = _maxHP > 0 ? (float)currentHP / _maxHP : 0f;
            
            if (animate && previousHP != currentHP)
            {
                // 受伤闪烁
                if (currentHP < previousHP)
                {
                    StartCoroutine(FlashDamage());
                }
                
                // 开始动画
                if (_hpAnimCoroutine != null)
                {
                    StopCoroutine(_hpAnimCoroutine);
                }
                _hpAnimCoroutine = StartCoroutine(AnimateHP());
            }
            else
            {
                UpdateHPImmediate();
            }
        }
        
        private void UpdateHPImmediate()
        {
            _currentDisplayHP = _targetHP;
            
            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = _currentDisplayHP;
            }
            
            UpdateHPText();
        }
        
        private void UpdateHPText()
        {
            if (hpText != null)
            {
                hpText.text = $"{_currentHP}/{_maxHP}";
            }
        }
        
        private IEnumerator AnimateHP()
        {
            while (Mathf.Abs(_currentDisplayHP - _targetHP) > 0.001f)
            {
                _currentDisplayHP = Mathf.MoveTowards(_currentDisplayHP, _targetHP, hpAnimSpeed * Time.deltaTime);
                
                if (hpFillImage != null)
                {
                    hpFillImage.fillAmount = _currentDisplayHP;
                }
                
                yield return null;
            }
            
            _currentDisplayHP = _targetHP;
            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = _targetHP;
            }
            
            UpdateHPText();
        }
        
        private IEnumerator FlashDamage()
        {
            if (hpFillImage == null) yield break;
            
            hpFillImage.color = damageFlashColor;
            yield return new WaitForSeconds(flashDuration);
            hpFillImage.color = _originalFillColor;
        }
        
        #endregion
        
        #region 意图显示（敌人专用）
        
        /// <summary>
        /// 显示敌人意图
        /// </summary>
        /// <param name="icon">意图图标</param>
        /// <param name="damage">单次伤害（0则不显示）</param>
        /// <param name="hitCount">攻击次数（1则不显示次数）</param>
        public void ShowIntent(Sprite icon, int damage, int hitCount = 1)
        {
            if (intentPanel == null) return;
            
            intentPanel.SetActive(true);
            
            if (intentIcon != null)
            {
                intentIcon.sprite = icon;
                intentIcon.gameObject.SetActive(icon != null);
            }
            
            if (intentDamageText != null)
            {
                if (damage > 0)
                {
                    intentDamageText.text = damage.ToString();
                    intentDamageText.gameObject.SetActive(true);
                }
                else
                {
                    intentDamageText.gameObject.SetActive(false);
                }
            }
            
            if (intentHitCountText != null)
            {
                if (hitCount > 1)
                {
                    intentHitCountText.text = $"x{hitCount}";
                    intentHitCountText.gameObject.SetActive(true);
                }
                else
                {
                    intentHitCountText.gameObject.SetActive(false);
                }
            }
        }
        
        /// <summary>
        /// 隐藏意图
        /// </summary>
        public void HideIntent()
        {
            if (intentPanel != null)
            {
                intentPanel.SetActive(false);
            }
        }
        
        /// <summary>
        /// 使用 EnemyActionPattern 更新意图显示
        /// </summary>
        public void UpdateIntent(EnemyActionPattern intent)
        {
            if (intent == null)
            {
                HideIntent();
                return;
            }
            
            int hitCount = intent.actionType == EnemyActionType.MultiAttack ? intent.hitCount : 1;
            int damage = intent.value;
            
            // 非攻击类行动不显示伤害
            if (intent.actionType == EnemyActionType.Buff || 
                intent.actionType == EnemyActionType.Block)
            {
                damage = 0;
            }
            
            ShowIntent(intent.intentIcon, damage, hitCount);
        }
        
        #endregion
    }
}

