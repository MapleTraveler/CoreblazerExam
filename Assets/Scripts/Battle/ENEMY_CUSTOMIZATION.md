# 敌人自定义指南

## 概述

敌人系统采用**杀戮尖塔式**的行动模式，即敌人按预设的行动序列循环执行。

## 如何创建新敌人

### 1. 创建 EnemyConfigSO 资源

1. 在 Unity 编辑器中，右键点击 `Assets/ScriptableObjects/Enemies/`
2. 选择 `Create > LinkGame > Enemy`
3. 命名为你的敌人名称（如 `Enemy_Slime`）

### 2. 配置基础属性

```
Enemy Name: 敌人名称（显示用）
Max HP: 最大生命值
Sprite: 敌人头像/图标（用于UI显示）
Spine Data: Spine动画资源（可选，用于战斗表现）
```

### 3. 配置行动模式（核心）

在 `Action Pattern` 列表中添加行动：

#### 行动类型说明

| 类型 | 说明 | Value 含义 |
|------|------|-----------|
| **Attack** | 普通攻击 | 伤害值 |
| **HeavyAttack** | 重击 | 伤害值（通常比Attack高） |
| **MultiAttack** | 多次攻击 | 攻击次数（每次1点伤害） |
| **Buff** | 增益 | Buff数值（可配合 `applyBuffToSelf` 使用） |
| **Debuff** | 减益 | Debuff数值（给玩家） |
| **Block** | 格挡 | 护盾值（可扩展） |

#### 示例配置

**简单敌人（3回合循环）：**
```
回合1: Attack (value=10)        → 造成10点伤害
回合2: Attack (value=10)        → 造成10点伤害
回合3: HeavyAttack (value=20)    → 造成20点伤害
```

**复杂敌人（4回合循环）：**
```
回合1: Attack (value=8)          → 造成8点伤害
回合2: Buff (value=5, applyBuffToSelf=true) → 给自己加攻击力
回合3: Attack (value=8)          → 造成8点伤害（有Buff加成）
回合4: MultiAttack (value=3)    → 连续攻击3次
```

### 4. 配置意图显示

每个行动需要配置：
- **Intent Icon**: 意图图标（显示在UI上，让玩家知道敌人下回合要做什么）
- **Intent Description**: 意图描述文字（如"攻击10点"、"重击20点"）

## 代码扩展（高级）

### 自定义行动效果

如果需要更复杂的行动效果，可以修改 `Enemy.cs` 的 `ExecuteIntent` 方法：

```csharp
case EnemyActionType.CustomAction:
    // 你的自定义逻辑
    break;
```

### 添加Buff系统

当前 `Enemy.cs` 有基础的Buff框架，可以扩展：

```csharp
// 在 Enemy.cs 中添加
private int _attackBonus = 0; // 攻击力加成

// 在 ExecuteIntent 中应用Buff
int finalDamage = CurrentIntent.value + _attackBonus;
```

### 添加护盾系统

在 `Enemy.cs` 中添加护盾逻辑：

```csharp
private int _block = 0; // 当前护盾值

public void AddBlock(int amount)
{
    _block += amount;
}

public void TakeDamage(int damage)
{
    // 先扣除护盾
    if (_block > 0)
    {
        int remainingDamage = damage - _block;
        _block = Mathf.Max(0, _block - damage);
        damage = Mathf.Max(0, remainingDamage);
    }
    
    // 再扣除生命值
    _currentHP = Mathf.Max(0, _currentHP - damage);
}
```

## 测试建议

1. **简单测试敌人**：创建一个只有1个行动的敌人，验证循环逻辑
2. **数值平衡**：根据玩家血量调整敌人伤害，确保战斗有挑战但不绝望
3. **意图显示**：确保UI能正确显示敌人下回合意图

## 常见问题

**Q: 敌人行动序列会循环吗？**  
A: 是的，会自动循环。如果配置了3个行动，会按 1→2→3→1→2→3... 循环。

**Q: 如何让敌人第一回合就显示意图？**  
A: 在 `Enemy` 构造函数中已经调用了 `PrepareNextIntent()`，所以第一回合就有意图。

**Q: 可以动态改变敌人行动吗？**  
A: 可以，但需要修改代码。当前设计是静态序列，如需动态可以：
- 在 `Enemy.cs` 中添加条件判断
- 或使用状态机控制行动选择

