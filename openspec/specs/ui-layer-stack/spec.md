## Purpose

定义 UI 层级栈管理系统，统一管理所有 UI 面板的注册、打开/关闭、排序层级、输入阻断、暂停计数，以及面板间覆盖/叠加的层级关系。

---

## ADDED Requirements

### Requirement: UI 层注册描述符

系统 SHALL 允许每个 UI 面板通过一个描述符注册自身，声明其唯一标识、视觉类型、是否吞输入、是否暂停、是否持久。

描述符字段：
- `Id`：唯一标识
- `Type`：`Floating`（叠加，不隐藏下层）或 `Fullscreen`（覆盖，隐藏下层）
- `BlockInput`：是否吞游戏输入
- `PauseGame`：是否暂停游戏
- `Persistent`：`ClearAll` 是否保留该层

#### Scenario: 注册一个全屏暂停面板

- **WHEN** 暂停菜单用 `Type=Fullscreen, BlockInput=true, PauseGame=true` 注册
- **THEN** 打开它时吞输入、暂停游戏、并隐藏其下所有层

#### Scenario: 注册一个悬浮 HUD

- **WHEN** HUD 用 `Type=Floating, BlockInput=false, PauseGame=false, Persistent=true` 注册
- **THEN** 打开它时不吞输入、不暂停、不隐藏任何层
- **AND** `ClearAll` 不会关闭它

---

### Requirement: 打开 UI 入栈

系统 SHALL 在打开 UI 时将其压入栈顶，并按打开顺序分配排序层级。

- 打开 `Fullscreen` 层时 SHALL 隐藏其下所有层（覆盖）。
- 打开 `Floating` 层时 SHALL NOT 隐藏其下层，仅渲染在其上方（叠加）。

#### Scenario: 全屏覆盖下层

- **WHEN** 栈中已有主菜单（Fullscreen），再打开设置面板（Fullscreen）
- **THEN** 主菜单被暂时隐藏
- **AND** 设置面板显示在其上方
- **AND** 关闭设置面板后主菜单重新显示

#### Scenario: 悬浮叠加在层上

- **WHEN** 栈中已有全屏面板，再打开一个悬浮弹窗（Floating）
- **THEN** 全屏面板保持可见
- **AND** 悬浮弹窗渲染在其上方

---

### Requirement: 关闭 UI

系统 SHALL 支持三种关闭操作：
- 关闭最顶层（弹栈顶一层）
- 关闭指定层（弹到并含指定层，级联关闭其上的所有子层）
- 清空（弹到 `Persistent` 层为止，默认停在 HUD）

#### Scenario: 关闭指定全屏层级联关闭子层

- **WHEN** 栈为 `[HUD, 主菜单, 设置]`，调用关闭主菜单
- **THEN** 设置面板与主菜单一起关闭，仅剩 HUD

#### Scenario: 清空停于 HUD

- **WHEN** 栈为 `[HUD, 暂停菜单, 背包]`，调用 `ClearAll`
- **THEN** 暂停菜单与背包关闭，HUD 保留并显示

---

### Requirement: 输入阻断派生

系统 SHALL 从栈内容派生「是否吞游戏输入」：当栈中存在任一「有效 `BlockInput=true`」的层时，游戏输入被阻断。

#### Scenario: 关闭最后一个吞输入层恢复输入

- **WHEN** 栈中仅剩一个 `BlockInput=true` 的层，关闭它
- **THEN** 游戏输入恢复

#### Scenario: 关闭嵌套吞输入层不恢复输入

- **WHEN** 栈中有两层都 `BlockInput=true`，关闭最顶一层
- **THEN** 游戏输入仍被阻断（下层仍吞输入）

---

### Requirement: 暂停计数派生

系统 SHALL 从栈内容派生暂停计数，其值为栈中「有效 `PauseGame=true`」的层数。

- 计数从 0 变为 1 时 SHALL 发布暂停请求事件。
- 计数从 1 变为 0 时 SHALL 发布恢复事件。
- 计数在 1 以上变化时 SHALL NOT 发布恢复事件。

#### Scenario: 关闭嵌套暂停层不恢复

- **WHEN** 栈为 `[暂停菜单, 背包]`，两者都 `PauseGame=true`（计数=2），关闭背包
- **THEN** 计数变为 1，不发布恢复事件，游戏保持暂停

#### Scenario: 关闭最后一个暂停层恢复

- **WHEN** 栈中仅剩一个 `PauseGame=true` 的层，关闭它
- **THEN** 计数变为 0，发布恢复事件

---

### Requirement: 打开时覆盖默认属性

系统 SHALL 允许在打开 UI 时按参数覆盖 `PauseGame` 与 `BlockInput` 的默认值；未传参时使用描述符默认值。

#### Scenario: 快捷键打开背包不暂停

- **WHEN** 背包默认 `PauseGame=true`，以 `pauseOverride=false` 打开
- **THEN** 打开背包不暂停游戏
- **AND** 背包仍吞输入（`BlockInput` 默认 `true` 未被覆盖）

---

### Requirement: 状态驱动的 UI 协调

系统 SHALL 由一个集中的协调器订阅游戏状态变化事件，映射「游戏状态 → 开关哪些面板」，而非由各状态自行构建 UI。

#### Scenario: 进入游戏状态显示 HUD

- **WHEN** 状态机发布进入 `Playing` 状态的事件
- **THEN** 协调器调用 `ClearAll` 清到 HUD，并显示 HUD

#### Scenario: 进入主菜单状态显示主菜单

- **WHEN** 状态机发布进入 `MainMenu` 状态的事件
- **THEN** 协调器清空面板并打开主菜单面板
