# WyrmTavern 开发约定

工程使用 Unity 6000.6.0f1。从 `Assets/Scenes/Boot.unity` 进入游戏，当前起始地点是渡口酒馆 `FerryTavernEntranceView`。调整柜台、门或桌椅时，也可以直接打开这张大厅场景进行调试。

## 目录和代码

| 内容 | 存放位置 | 酒馆里的例子 |
| --- | --- | --- |
| 跨地点服务 | `Assets/Scripts/Manager` | `SceneLoadManager` 负责一次地点切换的完整生命周期，组件挂在 `Persistent`。 |
| 玩法和地图行为 | `Assets/Scripts/<系统>/Logic` | `Map/Logic/HallServiceDoor` 负责一扇门的开合及门牌显示。`Transition/Logic/ScenePortal` 负责请求进入目标地点。 |
| 数据类型与数据文件 | `Assets/Scripts/<系统>/Data`、`Assets/GameData/<系统>/<地点>` | `TradeScreenPlan.cs` 定义字段，`GameData/Trade/FerryTavern/scene.json` 配置货物、格子和贴图位置。 |
| 界面与通用脚本 | `Assets/Scripts/UI/<功能>`、`Assets/Scripts/Utilities` | `UI/Trade/EntranceTradeView` 负责柜台交互，`UI/Scene/FadePanel` 负责转场，`Utilities/Singleton` 提供单例基类。 |
| Unity 素材 | `Assets/Art/<地点>`、`Assets/Tilemaps/Tiles/<地点>` | PNG 与材质放前者，引用精灵的 Unity Tile 资产放后者。移动已有素材时连同同名 `.meta` 一起移动。 |
| 场景、编辑器和预览 | `Assets/Scenes`、`Assets/Editor/Map`、仓库根目录的 `Art/FerryLanding` | Unity 场景、地图重建工具、网页和美术评审图各有固定入口。 |

类型、方法、属性和 C# 文件使用 PascalCase，字段、参数、局部变量使用 camelCase。一个可挂载的组件对应一个同名文件。Inspector 配置使用 `[SerializeField] private`，外部需要读取状态时提供只读属性。布局 JSON 保留序列化字段原名。新模块用 `WyrmTavern.<模块>` 命名空间，渡口已有组件归 `WyrmTavern.FerryLanding`。需要跨场景订阅的组件在 `OnEnable` 订阅，在 `OnDisable` 解订。新增 Manager 时按它拥有的共享状态命名，并明确由哪个场景创建它。

两个参考项目对 ScriptableObject 的拼写有差异，例如 `SceneData_SO` 和 `RoomDataSO`。酒馆新增这类配置时统一用 `DataSO` 后缀，类型放系统的 `Data`，实例放 `GameData`。以后出现多处共用的客人、家具或 UI 组件组合时，预制体放 `Assets/Prefabs/<系统>`。素材的文件名被布局 JSON 当作查找键使用，改名时须一并更新配置。

物品代码放 `Assets/Scripts/Item/Data/<一级分类>`。新增同类物品时，在 Unity 用 `Assets > Create > Wyrm Tavern > Items` 创建对应的款式资产，存到 `Assets/GameData/Item/<一级分类>`。给每个款式填一个稳定且唯一的 `definitionId`，再填名称、贴图、占格、参考价和该类特有的配置。`CreateItem(quality)` 从款式建立一件具有独立编号的实物。新分支只有在实物有专属状态时才需要新增 `ItemDetails` 子类。库存、任务、人物和战斗等系统待接入的部分先在对应数据类留注释。现有柜台示例继续读取渡口的布局 JSON。

## 场景与视角

`Boot` 是 Build Profiles 的启动场景。它加载 `Persistent`，由其中唯一的 `SceneLoadManager` 接管地点。运行时地点通过 Addressables 的本地 `Scenes` 组加载，引用使用 `AssetReference`。游戏切换地点时，管理器先等新场景加载成功并设为活动场景，再卸载旧地点，`Persistent` 随游戏保留。需要离场保存或到场刷新的系统可以订阅 `BeforeSceneUnload` 和 `AfterSceneLoad`。

`Persistent` 中的 `GameManager` 持有当前天数、时段和金币。游戏流程通过 `SetDate` 更新天数和时段，交易结算可调用 `TryAddGold` 和 `TrySpendGold`。`StatusBarView` 只负责显示，场景与交易画面在状态栏下方适配屏幕。顶栏素材放在 `Assets/Art/UI/HUD`，日期与时段靠左，金币靠右，中间留作后续扩展。

点击顶栏「角色」或按 Tab 可打开随身菜单。菜单在左上读取同一笔金币，角色页读取 `GameManager.PlayerCharacter`。各页共用 `Assets/Resources/UI/CharacterMenuSkin.asset` 中的羊皮纸、酒馆徽记、半透明九切片边框、中文字库与墨迹材质。新增列表时复用 `Assets/Prefabs/UI/Menu/MenuScrollList.prefab`，每个列表独立裁切、滚动。性格和天赋统一显示为「特性」。

角色模板由 `CharacterDefinitionDataSO.CreateCharacter()` 生成独立的 `CharacterDetails`。后续遭遇复用同一个角色和装备实物。角色数据在 `Assets/Scripts/Character/Data`，行动配置用 `BattleActionDataSO`。在 Unity 的 `Assets > Create > Wyrm Tavern` 下可以创建这两类配置。

`Persistent` 中的 `BattleManager` 管理当前战斗。每个 `CharacterDetails` 自己保存装备、永久习得的行动与六格准备。遭遇用 `TryBeginBattle` 交入参战者、阵营及控制者；可选行动目录用于解析可信定义。管理器在伏击及先攻前校验角色、装备实物和已准备行动，锁定本场清单。开战失败或战斗结束会释放锁。本地玩家及权威端 AI 用 `Submit` 提交行动。接入联机时，由服务端把已认证的发送者编号与 `BattleActionRequest` 分开传给 `SubmitFromController`。管理器拥有的 `BattleSession` 统一核对控制权、行动序号和规则，计算扣费、恢复、伤害和伤势，角色实物记录最终值。表现层监听 `ActionResolved` 读取已结算的结果。角色字段与回合效果的时钟见 `Design/恶龙酒馆-人物面板与基础属性草案.txt` 第七至十节。

普通攻击的伤害骰、固定伤害和命中骰修正配在武器款式上。角色通过 `Equipment.TryEquip` 穿戴武器，遭遇将角色交给 `BattleParticipant`，玩家或 AI 以 `BattleManager.NormalAttackActionId` 申请打击目标部位。`BattleActionResult.NormalAttack` 记录实际骰点、盾和部位甲的抵挡与磨损、扣血前后值。编辑模式下从 `Tools > Wyrm Tavern > Combat > 猎人射击持盾敌人` 可在 Console 对比同一箭有无酒馆情报时的结果。遭遇通过参战者的 `openingIntel`、`cell` 提供开场破绽及格位，选择部位前调用 `GetOpening(targetId)`。主动攻击的 `AttackImpact` 记录破绽消耗、绕甲、伤势和派生反击。盾甲耐久写回角色穿戴的实物；遭遇可给普通武器攻击配置 `normalAttackMagicBonus` 作为已知的固定附加法术伤害。

修改战斗结算后，在 Unity 编辑模式运行 `Tools > Wyrm Tavern > Combat > 运行战斗回归测试`。测试使用固定种子和独立遭遇，Console 报告通过的用例与失败断言。批处理可用 `-executeMethod WyrmTavern.Combat.Editor.BattleRegressionSuite.Run`。

遭遇已确认伏击成功时，通过 `TryBeginBattle` 额外传入 `BattleAmbush`。管理器先结算一次普通攻击，再为仍可行动的角色掷先攻。开场战报在 `OpeningAmbush`，先攻骰与固定顺序在 `InitiativeOrder`。编辑器的 `Tools > Wyrm Tavern > Combat > 猎人伏击持盾守卫` 可对照守卫首次行动前的出手次数。

普通游玩过程中不显示悬停文字、按键说明或其他操作提示。操作教学统一放在开发末期接入的教程系统里。

**以接入可进入的厨房为例。** 在 `Assets/Scenes` 创建地点场景，将其加入 Addressables 的 `Scenes` 组，地址沿用场景名。在门的交互对象上挂 `ScenePortal`，把目标场景拖入 `destination`，由门的点击交互调用 `Enter()`。厨房出口可以调用 `Return()` 回到上一个地点，也可以配置固定目的地。加载中的重复请求会被忽略。要在离开地点后保留库存、客人或门锁状态，把需要保留的数据交给常驻系统，再在场景载入后恢复。

**柜台是同一地点的局部视角。** 点击吧台显示交易界面，点击员工隔板返回大厅。这两步由 `EntranceTradeView` 完成，保留当前货物位置和当次来客。搭建阶段的 `FerryHallTilemap`、`FerryHallOccupied` 和 `FerryTavernManagement` 可从编辑器单独打开。

交易近景的来客姓名、预算和求购类别由 `GameData/Trade/FerryTavern/scene.json` 的 `customer` 字段提供。每件物品配置归属、类别和示例价格。`TradeDeal` 按台面物品计算买入、卖出和净额，在确认成交时检查双方余额和下柜容量，再修改金币和物权。`TradeLedgerView` 用 `ScrollRect` 展示明细，合计和成交按钮留在纸面底部。拖标题可以移动卷轴，点 × 关闭，点击客人重新打开。羊皮纸与开关街门的木牌素材放在 `Assets/Art/UI/Trade`。

`TradeItemDrag` 在客人待交易区、交易台面、老板下柜这三处网格预览拖放。Q 和 R 旋转，F 左右镜像。客货可以在待交易区与台面之间移动，老板货可以在下柜与台面之间移动。只有在 `TradeDeal.TryPlaceItem` 成功后才写入坐标和方向并刷新清单。买入结算时先为全部购入物品在下柜找空位，保持它们的方向，再更新所有权和余额。腾不出位置时保留交易原状。

大厅的出生点、地板边界、脚底障碍和门洞宽度由 `entrance-view-layout.json` 配置，`PlayerMovement` 使用这些区域判断通行，角色使用 WASD 移动。厨房和仓库开局关闭。点击门扇切换开关，走进门前感应范围时会开门。每扇门在开门或有人通过后独立计时，默认 5 秒，门槛无人时关闭。计时可在 Inspector 调整。停留在门前时，门关闭后可以点开，也可以退开再走近触发开门。当前跨门槛会隐藏角色，按 R 回到所进的门前。房间制作完成后，将配置好目标地点的 `ScenePortal` 指定为该门的「房间入口」，跨门槛即可请求正式转场。

## Tilemap 与遮挡

地图布局在 `Assets/GameData/Map/FerryTavern`。每个图层填写 `sortingLayer` 和 `order`。Sorting Layer 决定大类前后关系，`order` 决定同类的绘制顺序。构建器按顺序为分开的 Tilemap Renderer 安排位置，包括同一布局层中需要拆开的重叠部件。

| Sorting Layer（由后向前） | 大厅中的用途 |
| --- | --- |
| `Ground Bottom` / `Ground Middle` / `Ground Top` | 石板地、窗光、后墙与墙上的固定构件。 |
| `Stuff1` | 门扇、门牌、门垫、楼梯、酒桶和酒柜等固定设施。 |
| `Instance` | 吧台、隔板、可摆家具与人物。需要在人或桌椅前后穿行时，同层按脚底位置排序，可参考满座试走场景。 |
| `Front1` | 应盖住室内对象的前墙等前景。 |

例如，隔板和吧台同属 `Instance`，隔板的布局顺序为 17，吧台为 18，因此柜角会遮住隔板根部。门牌作为门的子层，开门时可随门扇隐藏。GameObject 的 `Tilemaps` 和 `Character` 层用于对象筛选，灯光的 Rendering Layers 另行管理。

修改布局后，在 Unity 选择 `Tools > Wyrm Tavern > Rebuild Entrance View From Layout` 重建当前入口大厅，再检查厨房门牌、隔板根部和地面前景的遮挡。交付浏览器预览时，从仓库根目录运行 `node Art/FerryLanding/management-tilemap/sync-preview-layout.mjs` 同步离线预览数据。调整交易画面时，同时检查从大厅点柜台、再点隔板返回的往返流程。

## 参考来源

场景启动和管理职责参考 `TaiXuDaoCangLu/Assets/Scripts/Transition/Logic` 与 `Universe-of-ShanHai/Assets/Scripts/Manager/SceneLoadManager.cs`。目录采用两者共用的 `Scripts`、`Art`、`GameData`、`Scenes` 分工，系统内部采用太虚的 `Logic/Data`，编辑器工具采用山海的顶层 `Editor`。Tilemap 层名取自太虚的地图场景，人物与物件在同层用顺序控制遮挡。
