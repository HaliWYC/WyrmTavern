# WyrmTavern 开发约定

工程使用 Unity 6000.6.0f1。从 `Assets/Scenes/Boot.unity` 进入游戏，当前起始地点是渡口酒馆 `FerryTavernEntranceView`。调整柜台、门或桌椅时，也可以直接打开这张大厅场景进行调试。

新会话从 [Codex 开发交接](CODEX_HANDOFF.md) 按任务查找当前实现、资源目录和验证入口。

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

物品代码放 `Assets/Scripts/Item/Data/<一级分类>`。新增同类物品时，在 Unity 用 `Assets > Create > Wyrm Tavern > Items` 创建对应的款式资产，存到 `Assets/GameData/Item/<一级分类>`。给每个款式填一个稳定且唯一的 `definitionId`，再填名称、贴图、占格、参考价和该类特有的配置。选中款式，在 Inspector 顶部「新物品的默认值」下设置默认品质和默认成色（0–100）。`CreateItem()` 与 `CreateBatch(producedServings)` 使用款式的 `defaultQuality` 和 `defaultQualityScore` 创建实物。创建时可单独覆盖品质、成色或两者，修改款式只影响之后创建的实物。实物的 `Quality` 表示六种品质之一，`QualityScore` 是同品质内 0–100 的整数成色。序列化保留 `quality` 存成色，`qualityTier` 存品质，旧分数原样读取。新分支只有在实物有专属状态时才需要新增 `ItemDetails` 子类。库存、任务、人物和战斗等系统待接入的部分先在对应数据类留注释。现有柜台示例继续读取渡口的布局 JSON。

## 场景与视角

`Boot` 是 Build Profiles 的启动场景。它加载 `Persistent`，由其中唯一的 `SceneLoadManager` 接管地点。运行时地点通过 Addressables 的本地 `Scenes` 组加载，引用使用 `AssetReference`。游戏切换地点时，管理器先等新场景加载成功并设为活动场景，再卸载旧地点，`Persistent` 随游戏保留。需要离场保存或到场刷新的系统可以订阅 `BeforeSceneUnload` 和 `AfterSceneLoad`。

`Persistent` 中的 `GameManager` 持有世界时钟 `Clock` 和金币。日期、HH:mm 和时段从同一游戏分钟数派生。场景自由活动每过现实 10 秒推进一分钟。需要占用一段游戏时间的行动调用 `Clock.AdvanceMinutes`，以 `Clock.PauseNaturalTime()` 暂停自然流逝，离开该交互时释放；旧的 `SetDate` 仍可设置天数和时段，交易结算可调用 `TryAddGold` 和 `TrySpendGold`。`StatusBarView` 只负责显示，场景与交易画面在状态栏下方适配屏幕。顶栏素材放在 `Assets/Art/UI/HUD`，日期与时段靠左，金币靠右，中间留作后续扩展。

点击顶栏「角色」或按 Tab 可打开随身菜单。菜单在左上读取同一笔金币，角色页读取 `GameManager.PlayerCharacter`。各页共用 `Assets/Resources/UI/CharacterMenuSkin.asset` 中的羊皮纸、酒馆徽记、半透明九切片边框、中文字库与墨迹材质。新增列表时复用 `Assets/Prefabs/UI/Menu/MenuScrollList.prefab`，每个列表独立裁切、滚动。性格和天赋统一显示为「特性」。

菜单中 Z、C 分别向前、向后轮转分页。角色页的「角色 / 伤势」竖签共用同一角色、等级进度和身份区。伤势人形与经络纹是两张对齐的 192×320 透明图，实际受伤范围按 `BodyPartInjury` 的层数与进度叠画。调整底图姿态时同步更新部位轮廓。特性印签的颜色由菜单皮肤按 `qualityTier` 配置，印签上的品阶编号与颜色共用同一个档位。

新绘制的游戏美术应作为可独立引用的 Unity 素材保存在 `Assets/Art`，同时保留对应的 `.meta`。随身菜单装饰在 `CharacterMenuSkin` 注册后供各页复用。例如专精页的四芒铜印用于标识可分配的专注点，龙翼墨纹用于分隔研习信息。文字和读数由界面绘制，便于更换字体或更新数据。

每次交付美术前，先在原尺寸和实际游戏尺寸检查中世纪卡通像素风格是否统一，参考 Never’s End 的造型和色块节奏，检查轮廓、材质、结构、遮挡和受力。角色和生物动作还要按各自的身体结构检查关节弯曲方向、重心和支撑点，逐帧与正常速度都要看。人形步行重点检查异侧摆臂、肩肘腕分段、膝向前屈、落脚和离地、脚滑、循环接缝和衣装穿插。亚瑟八向三渲二试样的[检查方法](Art/FerryLanding/management-tilemap/isometric/Blender/README.md)包含真实骨架检查和像素成品复核。

新增物品图标时，在 Sprite Editor 用一个矩形包住整件物品的所有可见像素，将透明外边距裁到轮廓，Pivot 选 Center，再把该切片赋给款式的贴图。修改已引用的切片时保留原切片和 `.meta`，拖动矩形边界即可。背包、穿戴格和信息卡用 `ItemIconLayout.Fit` 把切片等比居中；款式的交易占格单独配置。旧柜台 JSON 直接读取 PNG，导出独立柜台贴图时也要裁齐透明外边距。

专精页读取当前人物的 23 门专精。界面用「预计上限」显示该门训练开始明显放缓的等级，「专精点」显示本门可用于修习的余额。「专注点」由角色持有，可投入不同门类。修习刻度从 50 到 300 级依次标为第一至第六层，只显示等级和层名。前五层使用 `Persistent` 场景的 `GameManager` 中配置的 `SpecializationTreeDataSO` 节点，第六层按原有规则补充本门专精点。

角色创建、战斗和日常地图（含酒馆）共用 `CharacterDetails.Appearance`。模板的 `startingAppearance` 初始化角色自己的搭配。以 `ModularCharacterIdle.Bind(character)` 绑定地图表现，菜单和柜前来客也按这套外观、同一脚底锚点绘制。本轮 Q 版母稿在 `Art/FerryLanding/humanoid-base/Source/Chibi/wardrobe-master.png`。底模、脸、胡须、头发和衣装独立配搭。统一绘制正、背、右三向，朝左的每一帧绕同一脚底锚点翻转。

新的人形角色从 `BaseHumanAppearance` 的底模开始搭配。待机、步行和奔跑的帧长、步幅及走跑关节轨迹统一取自 `Source/Chibi/TavernGait/locomotion.json`（相对于角色美术目录 `Art/FerryLanding/humanoid-base`）。衣装在同一张静止底稿上对齐肩、腰、膝和脚跟，再套用底模动作。正、背面走跑以两只脚各自的前进线检查落脚，披肩、箭袋和发梢按同一帧随动。新部件同时预览穿上、卸下与跨角色混搭，重点检查手摆开后露出的衣料、卸下胡须后露出的领口，以及头发和耳缘的遮挡。

同一版型的防具配件放在 `Source/Chibi/Armor/<配件名>`。按原稿坐标保存 336×432 的透明 `Front.png`、`Right.png`、`Back.png`。衣身对齐胸背，衣袖对齐肩、肘、腕，裤管对齐同侧髋膝，靴筒对齐小腿，鞋底对齐脚掌。需要收去原衣、旧鞋等底边时，在同一目录放灰度图，例如 `Right.cover.png`，白色擦除底层、黑色保留。将 `Layers/<新款名>Outfit/fit.json` 配成例如 `{"template":"VeteranOutfit","pieces":["QuiltedSleeves","RidingBoots"]}`。生成器按列表顺序逐件处理遮挡和绘图，再按该版型生成各方向和各动作的整套衣装。新建款式时完整运行 `bake_motion.py`、`bind.py`，再运行 `bind.py --check`。若轮廓超出原来的裁片，需重新对位袖口、裤管或鞋楦；用抬臂、双腿交叉、后脚离地和倒地帧复查。

调整角色原稿，依次在 `Art/FerryLanding/humanoid-base/Source/Chibi` 运行 `prepare_layers.py`、`bake_motion.py` 与 `bind.py`。三步分别重新对位可替换图层、输出各动作图集、绑定 Unity 款式。游戏用图在 `Assets/Art/Characters/HumanoidBase/Chibi`，共用部件款式在 `Assets/GameData/Character/Appearance/Chibi`。新增发型、胡须与衣装时，复查耳廓、嘴线、袖口、手和靴口的遮挡。用 `Tools > Wyrm Tavern > Characters > 四向动作预览` 逐帧检查，再在大厅默认缩放下检查脚步和衣装。正式部件包含待机、步行、奔跑与六个战斗动作，`bind.py --check` 可检查图集、镜像与绑定。

动作表现可调用 `TryPlayAction`。出手、受击、闪避、跳跃播放完会回到待机，格挡用 `ReleaseGuard` 收手，倒地保持末帧直至调用 `ReturnToIdle`。动作画面由表现层驱动，伤害、命中与行动许可仍由战斗管理器结算。

角色模板由 `CharacterDefinitionDataSO.CreateCharacter()` 生成独立的 `CharacterDetails`。后续遭遇复用同一个角色和装备实物。角色数据在 `Assets/Scripts/Character/Data`，行动配置用 `BattleActionDataSO`。在 Unity 的 `Assets > Create > Wyrm Tavern` 下可以创建这两类配置。

随身菜单的背包采用 8×6 格。物品款式的 `weightGrams` 用整数克填写，界面以公斤显示。开局只有玩家。要测试猎人和守卫的行囊，可在 Unity 运行期间从 `Persistent > GameManager` 的组件菜单选择「背包测试/加入猎人与守卫」，背包页随即显示切换箭头，角色页显示当前携带人的 `MovementCellsPerTurn`。试装队友、初始装备与有限战利品配置在 `GameData/Character/FerryTavern/FerryExpeditionLoadout.asset`，`GameManager` 保存本次游玩的队员与剩余战利品。

点击战利品可自动装入，也可拖到指定空位。拖动期间 Q／R 向左／右旋转，F 沿屏幕水平方向翻转。成功落位后保存方向，放置失败或切页时恢复原状。分类筛选只绘制匹配物品，所有物品仍占用各自原来的格子。放回战利品后负重和移动格数随实物重新计算。

背包页左侧的十二个穿戴格支持与包内装备互拖。拖向穿戴格时用 `CharacterEquipment.TryEquipFromBackpack`，从穿戴格拖向包内空格或可见装备时用 `TryMoveToBackpack`。同名的 `Can` 方法为落点着色；松手时重新校验部位、战斗锁与完整占格。直接卸下按指定位置和朝向放置。交换时优先利用换上物品腾出的空间，也可在其他空位转向收纳。长弓与短弓装备在左手 `OffHand`，此时右手 `MainHand` 可空置或装备一件独立箭袋。弓和箭袋可单独换装，替下剑盾则须为两件旧装备同时找到空位。人物状态中的武器普攻及各部位防护读取当前穿戴的实物，防具与盾牌按当前耐久折算。

`Persistent` 中的 `BattleManager` 管理当前战斗。每个 `CharacterDetails` 自己保存装备、永久习得的行动与六格准备。遭遇用 `TryBeginBattle` 交入参战者、阵营及控制者；可选行动目录用于解析可信定义。管理器在伏击及先攻前校验角色、装备实物和已准备行动，锁定本场清单。开战失败或战斗结束会释放锁。本地玩家及权威端 AI 用 `Submit` 提交行动。接入联机时，由服务端把已认证的发送者编号与 `BattleActionRequest` 分开传给 `SubmitFromController`。管理器拥有的 `BattleSession` 统一核对控制权、行动序号和规则，计算扣费、恢复、伤害和伤势，角色实物记录最终值。表现层监听 `ActionResolved` 读取已结算的结果。角色字段与回合效果的时钟见 `Design/恶龙酒馆-人物面板与基础属性草案.txt` 第七至十节。

普通攻击的伤害骰、固定伤害和命中骰修正配在武器款式上。角色通过 `Equipment.TryEquip` 穿戴武器，遭遇将角色交给 `BattleParticipant`，玩家或 AI 以 `BattleManager.NormalAttackActionId` 申请打击目标部位。`BattleActionResult.NormalAttack` 记录实际骰点、盾和部位甲的抵挡与磨损、扣血前后值。编辑模式下从 `Tools > Wyrm Tavern > Combat > 猎人射击持盾敌人` 可在 Console 对比同一箭有无酒馆情报时的结果。遭遇通过参战者的 `openingIntel`、`cell` 提供开场破绽及格位，选择部位前调用 `GetOpening(targetId)`。主动攻击的 `AttackImpact` 记录破绽消耗、绕甲、伤势和派生反击。盾甲耐久写回角色穿戴的实物；遭遇可给普通武器攻击配置 `normalAttackMagicBonus` 作为已知的固定附加法术伤害。

普通箭和火焰箭归为「装备 → 弹药 → 箭矢」，穿戴在右手的是箭袋。猎人箭袋可混装 24 支。点背包页里的箭袋可查看各款数量、选择箭种、装入或取出一支，也可把包里的箭拖到箭袋上。遭遇用右手穿戴的箭袋，射出一箭就消耗一件实物。行动请求可传箭矢款式的 definitionId，省略时沿用当前选择。结果里的 ArrowSpent 记录箭矢编号及射击前后的库存。试射入口是 `Tools > Wyrm Tavern > Combat > 猎人用普通箭与火焰箭射击`。

修改战斗结算后，在 Unity 编辑模式运行 `Tools > Wyrm Tavern > Combat > 运行战斗回归测试`。测试使用固定种子和独立遭遇，Console 报告通过的用例与失败断言。批处理可用 `-executeMethod WyrmTavern.Combat.Editor.BattleRegressionSuite.Run`。

遭遇已确认伏击成功时，通过 `TryBeginBattle` 额外传入 `BattleAmbush`。管理器先结算一次普通攻击，再为仍可行动的角色掷先攻。开场战报在 `OpeningAmbush`，先攻骰与固定顺序在 `InitiativeOrder`。编辑器的 `Tools > Wyrm Tavern > Combat > 猎人伏击持盾守卫` 可对照守卫首次行动前的出手次数。

物品信息卡在悬停时显示基础资料，按住 Shift 临时展开，松开恢复。在菜单皮肤的「物品信息卡样式」可选择鉴定册或货单。两者共用实物数据，在基础卡分别呈现成色和适用的耐久、纯度或新鲜度。背包、穿戴栏、箭袋和柜台共用 `UI/Tooltip`，显示鼠标所指实物的 `ItemDetails`。场景热点的操作说明和按键提示统一留给后续教程系统。

鉴定册的名称、页首和边缘共用品质色，边缘材质放在 `Assets/Art/UI/Menu/Ink/FolioQualityHeader.mat`。武器伤害与骰式读取武器款式，盾甲防护读取实物当前耐久下的数值。只有款式引用的柜台示例会注明「款式物抗」「款式魔抗」。装备款式的「关联招式」引用行动资产，基础卡显示招式名，按住 Shift 显示说明。

**以接入可进入的厨房为例。** 在 `Assets/Scenes` 创建地点场景，将其加入 Addressables 的 `Scenes` 组，地址沿用场景名。在门的交互对象上挂 `ScenePortal`，把目标场景拖入 `destination`，由门的点击交互调用 `Enter()`。厨房出口可以调用 `Return()` 回到上一个地点，也可以配置固定目的地。加载中的重复请求会被忽略。要在离开地点后保留库存、客人或门锁状态，把需要保留的数据交给常驻系统，再在场景载入后恢复。

**柜台是同一地点的局部视角。** 大厅管理视角默认在顶栏下方居中显示整间酒馆。滚轮拉近可跟随角色，拉回最远档可看全景。点击吧台显示交易界面，点击员工隔板返回大厅全景。这两步由 `EntranceTradeView` 完成，保留当前货物位置和当次来客。搭建阶段的 `FerryHallTilemap`、`FerryHallOccupied` 和 `FerryTavernManagement` 是历史试摆名称，当前大厅调试入口为 `FerryTavernEntranceView`。

交易近景的来客姓名、预算和求购类别由 `GameData/Trade/FerryTavern/scene.json` 的 `customer` 字段提供。每件物品配置归属、类别和示例价格。`TradeDeal` 按台面物品计算买入、卖出和净额，在确认成交时检查双方余额和下柜容量，再修改金币和物权。`TradeLedgerView` 用 `ScrollRect` 展示明细，合计和成交按钮留在纸面底部。拖标题可以移动卷轴，点 × 关闭，点击客人重新打开。羊皮纸与柜台木牌素材放在 `Assets/Art/UI/Trade`。

来客进场至离店或转入大厅为一次接待。两种退场结束时结算 `GameManager.GuestVisitMinutes`（默认 5），成交、收起账单和临时切回管理视角都保留本次接待。柜台及背包右键物品可鉴定，确认时统一调用 `GameManager.TryCompleteAppraisal(item)`，耗时取 `AppraisalMinutes`（试玩暂定 3）。已鉴定状态跟随物品实物。可从 Unity 的 `Tools > Wyrm Tavern > Time > 验证世界时钟` 复测自然流逝、跨日与嵌套暂停。

`TradeItemDrag` 在客人待交易区、交易台面、老板下柜这三处网格预览拖放。Q 和 R 旋转，F 左右镜像。客货可以在待交易区与台面之间移动，老板货可以在下柜与台面之间移动。只有在 `TradeDeal.TryPlaceItem` 成功后才写入坐标和方向并刷新清单。买入结算时先为全部购入物品在下柜找空位，保持它们的方向，再更新所有权和余额。腾不出位置时保留交易原状。

大厅的出生点、地板边界、脚底障碍和门洞宽度由 `entrance-view-layout.json` 配置，`PlayerMovement` 使用这些区域判断通行，角色使用 WASD 步行，按住左或右 Shift 奔跑，松开恢复步行。厨房和仓库开局关闭。点击门扇切换开关，走进门前感应范围时会开门。每扇门在开门或有人通过后独立计时，默认 5 秒，门槛无人时关闭。计时可在 Inspector 调整。停留在门前时，门关闭后可以点开，也可以退开再走近触发开门。当前跨门槛会隐藏角色，按 R 回到所进的门前。房间制作完成后，将配置好目标地点的 `ScenePortal` 指定为该门的「房间入口」，跨门槛即可请求正式转场。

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
