# 恶龙酒馆 · Codex 开发交接

工程基线核对日期 2026-12-05。项目根目录为本文所在目录，所有路径均相对于这里。新会话按当前任务从下表选一行，再看对应源码和数据即可。[AGENTS.md](AGENTS.md) 是工程约定，既有玩法与 Demo 进度见[设计总览 TXT](Design/恶龙酒馆-全案与Demo进度（地图与世界观讨论版）.txt)。

**世界观与主线剧情**　现行依据为[整合稿 v2.5（八部分，含终局剧透）](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt)。[v2](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.txt)及[十卷两附录](Design/剧情/恶龙酒馆_世界观与主线剧情全稿_Codex.txt)留档。按[项目差异清单](Design/剧情/世界观与主线剧情-项目差异清单.md)与[第七部分的知情条件](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L2381)区分史实、民间说法、角色认知和玩家进度。日记、家书、对白及结局以[第六部分完整演出](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L1789)为准。其中旧卷七至九沿用原编号。第八部分另述制作与魔神源。首次进入神封之地、掌握毁核方法、挑战龙后及最后抉择的条件见[首次远征、开放制作与终局](Design/剧情/首次远征、开放制作与终局.md)，均为设计依据，尚未接入试玩。

**王统与国家文化**　赫罗恩建立洛格瑞恩并凝聚诸国盟约。梅洛恩继承洛格瑞恩王位，平定短暂继位冲突后建立奥索尼亚，成为首任皇帝。后世的王权教会大战及圣剑第二次显世另属中兴之主的年代。八位地方开国者采用本轮首选工作名。阵营、地方物产与风俗分别查[第三部分](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L789)；国旗、国徽、御旗的分工查[第五部分](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L1587)，逐国取用见[九国文化与纹章](Design/Maps/帝国与九国纹章/九国文化与纹章.md)和[十面通用织旗图版](Design/Maps/帝国与九国纹章/帝国与九国通用旗.png)。奥索尼亚正式国徽收于盾尖。帝国与九国的动物主纹沿用渡口 Q 版角色的眉眼、暖棕轮廓和分簇阴影，见[旗徽配对图](Design/Maps/帝国与九国纹章/帝国与九国旗徽对照.png)与[十徽总览](Design/Maps/帝国与九国纹章/帝国与九国国徽总览.png)。 作者用[双语专名登记](Design/剧情/双语专名登记.md)另列正式名、工作译名、称号与占位，禁止把整份含剧透的资料导入玩家地图。

## 修改像素美术

[美术废稿总览](Art/美术废稿/index.html)按类别和造型阶段收录各版精修终稿。旧版互动样张保留运行所需的图集与脚本。新一轮迭代完成后，同一造型只归档最后一版。正式资源、可编辑母稿和重绘工具留在原目录，游戏运行时不依赖废稿。

人物、道具、界面与地图标记都在各自的原生网格上改色和修轮廓。人物每格对应 336 × 432 骨架画布的 3 × 3 纹素，可从[衣装调色板与网格](Art/FerryLanding/humanoid-base/Source/Chibi/wardrobe_pixels.py)和[人物放大样张](Art/FerryLanding/humanoid-base/chibi-pixel-detail.png)检查眉眼、箭羽与衣摆。渡口的小酒桶、陶壶和酒瓶从[柜台陈设原稿](Art/FerryLanding/management-tilemap/paint_pixel_fixtures.py)逐格生成。铜印、木牌和经络的导出入口在[界面素材绘制脚本](Art/FerryLanding/draw_interface_sprites.py)。

[索缇拉宫西式层台终稿](Art/美术废稿/城市与圣堂/09-索缇拉宫西式层台/索缇拉宫.png)保留作建筑美术参考。地图上的赫罗恩与其余城市、圣所共用[卡通像素色板和整数画笔](Design/Maps/九国舆图/地点图记/绘制图记/pen.mjs)。在仓库根目录运行 `node Design/Maps/九国舆图/地点图记/绘制图记/绘制像素母稿.mjs`，再按[图记索引](Design/Maps/九国舆图/地点图记/图记索引.md#修改图标)拼图、校验并更新网页。修改[地图筛选图例和龙栖驿亭](Design/Maps/九国舆图/像素原件)后，运行同目录的 `导出地图装饰.py`。通用旗与国徽从既有的索引色织旗、国徽母稿整数倍导出。

从仓库根目录运行 `python3 Art/校验像素素材.py` 核对正式贴图的导入参数、轮廓透明度与 39 个地点图格。场景窗光、投影、界面分层保留独立的透明色阶。舆图地形、地色、领土、淡旗与全景国界五层沿用羊皮纸画法。Unity 以点采样放大精灵，手机管线在现有 0.8 渲染比例上使用最近邻升采样。

## 当前做到哪里

- **正式可玩**　用 Unity **6000.6.0f1** 打开 [Boot.unity](Assets/Scenes/Boot.unity) 并 Play。玩家独自在渡口酒馆一楼开始。大厅四向走跑、门交互、柜前接待一位工匠、拖货成交、鉴定、角色／伤势、专精、背包和地图页已接通。游戏分钟与金币在大厅和柜台共用。
- **有规则、可独立验证**　六类物品、装备实物、负重、专精与特性、战前六格、攻击与防护、伏击和反击等已有数据和结算。战斗目前通过编辑器案例进入。定稿的模块化 Q 版角色已用于大厅、菜单和柜前，具备四向待机、走、跑与六个战斗动作。
- **待接入**　室外地图、厨房／仓库内景、二楼、完整营业日、正式战场、组队委派与磁盘存档。目前跨厨房或仓库门槛会隐藏角色，按 R 回到门前。九国与洛希的[地图底稿](Design/Maps)用于设计讨论。[九国地貌图层](Design/Maps/九国地貌图层.webp)与[地理底稿](Design/Maps/人类九国地理底稿.json)共用坐标；修改山河、湖岸或岛链后，用[地貌绘制脚本](Design/Maps/绘制九国地貌.py)重绘。国名、简称与地方地貌查[v2.5 §3.4](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L940)，原型城市与旧标签查[v2.5 §3.6](Design/剧情/恶龙酒馆_世界观剧情与地图设定整合稿_v2.5.txt#L1019)。[波赫洛亚跨城旅行试算](Design/Maps/波赫洛亚-跨城旅行试算.md)对照当前朝圣路草图和洛希经尼里克到萨里奥拉的行程。具体店址与正式旅行耗时待定。

在酒馆按 M 可直接打开随身菜单的「地图」页，也可按 Tab 后点「地图」。地图铺满页签下方。九国的卡通像素织旗淡印在各自腹地，城标与国名在旗纹上方。全景用双色虚线描出陆上接壤处；拉近时虚线先退去，旗纹与领土色也逐渐融入地貌。群岛在主岛显示航星旗纹，海面保留水色。将指针放在想看的城址或地物上，滚动滚轮连续缩放，按住左键拖动平移。点「帝都」「王都」「城市」「圣所」可独立筛选对应的图记与题名。拉近后，城廓、街区、道路与屋顶按实际位置逐渐显现。Z／C 切换分页，地图上按 M、Esc 或 Tab 返回游戏。图面和城址来自[运行时地图配置](Assets/Resources/UI/HumanRealmsMap.asset)，操作及重绘入口见[制图说明](Design/Maps/九国舆图/制图说明.md)。

[城市迁移对照](Design/Maps/九国舆图/城市迁移对照.md)列出 31 个城点。赫罗恩、[阿尔戈与阿布尔](Design/Maps/九国舆图/灰帆港与石门城命名提案.md)已确认，另 28 处使用现行命名方案。灰帆港、石门城仅作旧图检索。31 座城市与八处教会总部各有独立的 [256 × 256 原生像素母稿](Design/Maps/九国舆图/地点图记/高清像素母稿)。现用简化版以主轮廓、完整支柱和大色块为主。可看[塞芙伦水轮和地图实拍](Design/Maps/九国舆图/地点图记/高清原图与地图实拍.html#nvp-central-c4)，或查阅[历次造型终稿](Art/美术废稿/城市与圣堂/README.md)。由 256 母稿生成[128 × 128 地图图格](Design/Maps/九国舆图/地点图记/像素母稿)供 Unity 与网页共用。帝都、王都、普通城市、圣所分别用 96、74、58、54 个菜单布局单位。图记只供快速识别地点，图中的形制、建筑和朝向不决定城内布局。拉近后图记在原址缩小并淡出，直接显示独立的城市底稿。Unity 与网页都不载入特殊建筑俯视试稿。[逐张查看母稿与游戏实拍](Design/Maps/九国舆图/地点图记/高清原图与地图实拍.html)。相邻城、堂各自可筛选，挨得近时用短线将移开的圣所图记连回原址。逐地的图形取材、像素母稿和重绘步骤见[城池与圣堂图记索引](Design/Maps/九国舆图/地点图记/图记索引.md)。

洛格瑞恩的王都后为奥索尼亚帝都，正式名为赫罗恩。城内的皇宫、圣湖分别定名索缇拉宫、索缇拉湖，外围三城采用 v2.5 方案。城区位置见[四城命名与帝都布局](Design/Maps/洛格瑞恩-四城命名与帝都布局.md)。按旧图标签「合流城」或九国城点 `nvp-central-c1` 可定位[帝都草图](Design/Maps/洛格瑞恩-帝都布局草图.json)。五片城区沿实际城垣合计约 213 平方公里，宫阙坊市、西北丘庭、西湾层台、北台河城和东渠市均有分图。湖西北的皇宫、圣湖、八派驻堂和两河汇口共用九国总图坐标。评审可打开[高清城图](Design/Maps/洛格瑞恩-帝都全图.png)。调整街坊后用[帝都分图生成脚本](Design/Maps/帝都制图/生成帝都分图.py)与[九国总图生成脚本](Design/Maps/帝都制图/生成九国总图.py)重绘两级交互地图。

洛格瑞恩的三座外围城市也可从九国总图进入。布兰诺、纳伯斯和塞芙伦分别有独立城图，历史原型、城中走法及六块临街预留地见[三城布局与图据](Design/Maps/洛格瑞恩诸城/三城布局与图据.md)。[三城全图](Design/Maps/洛格瑞恩诸城/洛格瑞恩三城全图.png)供并排评审。改动单城 JSON 后，用[三城图册生成器](Design/Maps/洛格瑞恩诸城/生成三城图册.py)和上段九国总图生成器同步。印图时给[导出脚本](Design/Maps/诸国王都/导出八国全图.cjs)传入 `--logres-towns`。

其余八国的王都各有一份[布局 JSON](Design/Maps/诸国王都)。[八城全图 PNG](Design/Maps/诸国王都/八国王都全图.png)用于并排查看城址和地形，[布局与历史图据](Design/Maps/诸国王都/八国王都布局与图据.md)列出每城的图幅、街区、通行路线及所参考的考古图版。调整街区后，用[王都图册生成脚本](Design/Maps/诸国王都/生成王都图册.py)生成独立 HTML，传入 `--notes` 和说明文件路径可同步更新图据。生成时会校验八个城点，以及阿拉塔、玛舒拉两处城内教会总部与九国图的坐标。 用[八城全图导出脚本](Design/Maps/诸国王都/导出八国全图.cjs)重绘 PNG；[九国总图生成脚本](Design/Maps/帝都制图/生成九国总图.py)从相同坐标绘制可放大的王都近景。

地图的公开名称沿用守望时代的地表知识。九国、王都和宫湖名可先出现；地下遗址入口、女皇的来历、天灾后情报随相应剧情揭示。地区通行、路线选择、旅行耗时和玩家发现情况属于后续玩法设计。

八国另外十八座主要城市的地形、街坊、地标和预留院地均可独立编辑。[帝国城市索引与图据](Design/Maps/八国诸城/帝国城市索引与图据.md)列出当前原型的 31 个城点，对照旧卷标签与各城历史图据；[十八城全图](Design/Maps/八国诸城/八国城镇全图.png)供并排查看。修改单城后，运行[城镇图册生成器](Design/Maps/八国诸城/生成八国城镇图册.py)及九国总图生成器。前者接受输出 HTML 路径和可选的 `--notes` 路径，同时核对法罗斯、帕林诺、阿扎兰、埃尔芬和芙洛拉的教会坐标。重绘全图时给导出脚本传入 `--realm-towns`。

九国图从大陆到街区共用同一套地理坐标。31 城的长宽各按原来的两倍绘制，城内米制数据与城际距离不变。七处海港、沿河城镇、索缇拉湖和洛希栈桥的投影与重绘步骤见[城区与城郊连续缩放](Design/Maps/九国舆图/制图说明.md#城区与城郊连续缩放)，可直接看[三个城址的同倍率对照](Design/Maps/九国舆图/海港湖岸与河谷同倍率对照.png)。

[洛希至冰霜圣堂](Design/Maps/九国舆图/地形绘制/洛希至冰霜圣堂.html)可直接检查山路，另有 [Unity 实拍](Design/Maps/九国舆图/地形绘制/洛希雪山与石阶.png)与[历次地形画法](Art/美术废稿/index.html#地形与街区)。山脊、林冠、耕地和水岸按连续地块分层绘制。原有 32 格地形图集保留，随身地图只用路标、石堆和石灯三格。改地貌时查[地形与缩放](Design/Maps/九国舆图/制图说明.md#地形与缩放)，按[重绘步骤](Design/Maps/九国舆图/制图说明.md#重绘)一起更新 Unity 与离线页。城外续画的地貌和路段只供地图显示。

[洛希街巷](Design/Maps/九国舆图/城内建筑/洛希街巷.html)从临街尺度打开地图。查看 Unity 实拍可对照[洛希码头](Design/Maps/九国舆图/城内建筑/洛希码头.png)和[赫罗恩宫院](Design/Maps/九国舆图/城内建筑/赫罗恩宫院.png)。随身地图与交互网页共用[俯视建筑](Assets/Art/UI/Map/HumanRealmsBuildingRoofs.png)和[街面](Assets/Art/UI/Map/HumanRealmsStreetPaper.png)。31 城以街区、干道和地标示意，补绘屋舍不占用地点或剧情编号。改城图后按[城内建筑](Design/Maps/九国舆图/制图说明.md#城内建筑)重导并运行 `python3 -B Design/Maps/九国舆图/城内建筑/核对叠层.py`，复查房屋与道路、广场、桥头及城门的衔接。

[迈纳洛城北林地](Design/Maps/九国舆图/地形绘制/迈纳洛林地.html)可直接滚轮查看林冠和树干。林地实拍可看[阔叶林](Design/Maps/九国舆图/地形绘制/迈纳洛城与林带.png)和[雪松林](Design/Maps/九国舆图/地形绘制/洛希雪松.png)。132 片林地按山坡、城郊水陆和道路留出空地，概览和近景共用树位与林窗。修改后按[重绘步骤](Design/Maps/九国舆图/制图说明.md#重绘)导出，装版时逐像素核对城郊遮挡。运行 `python3 -B Art/校验像素素材.py` 检查 Unity 图页与地形数据。

九国图按城图在屏幕上占用的像素宽度渐显细节。远处沿真实街区边界、城垣或湖岸画出轮廓，拉近后依次看清主街、街坊、支巷与建筑。通用城图的显隐范围在[城市绘图脚本](Design/Maps/诸国王都/绘制王都.js)，帝都和洛希的范围在[九国总图模板](Design/Maps/帝都制图/九国总图模板.html.in)。改动后重建九国图和八国城镇图册，在格拉斯、帝都与洛希的同一地物上往返缩放，再将城移到画面边缘，核对道路、屋顶和地名连续显隐。

## 按任务找入口

| 改动 | 先看哪里 | 改动应落在哪里 |
| --- | --- | --- |
| 新地点、进出门 | [StartGame](Assets/Scripts/Transition/Logic/StartGame.cs)、[SceneLoadManager](Assets/Scripts/Manager/SceneLoadManager.cs)、[ScenePortal](Assets/Scripts/Transition/Logic/ScenePortal.cs) | Boot 加载 [Persistent](Assets/Scenes/Persistent.unity)，由常驻管理器加载地点。新场景放 `Assets/Scenes`，加入本地 Addressables [Scenes 组](Assets/AddressableAssetsData/AssetGroups/Scenes.asset)，地址沿用场景名。用 `AssetReference` 配目的地，明确门两侧的落脚点。`TryReturn()` 只记上一个地点。 |
| 大厅、门、碰撞与家具 | [入口布局 JSON](Assets/GameData/Map/FerryTavern/entrance-view-layout.json)、[ManagementMapBuilder](Assets/Editor/Map/ManagementMapBuilder.cs)、[门逻辑](Assets/Scripts/Map/Logic/HallServiceDoor.cs) | JSON 管布局、出生点、障碍和门洞。地板／墙用 `Ground Bottom`、`Ground Middle`、`Ground Top`，固定设施用 `Stuff1`，家具与人物用 `Instance`，前景用 `Front1`。层内用 `order`。构建器会重新生成并保存 [正式大厅](Assets/Scenes/FerryTavernEntranceView.unity)，需长期保留的手挂组件也要能从构建器或预制体复现。 |
| 大厅方格与停步朝向 | [格心和验证步骤](Art/FerryLanding/management-tilemap/square-grid/试排说明.md)、[试走页](Art/FerryLanding/management-tilemap/square-grid/index.html)、[PlayerMovement](Assets/Scripts/Player/Logic/PlayerMovement.cs) | 正式大厅用 20 PPU、20 × 20 的 Tile。厨房与仓库各对齐一列，正门和楼梯各跨两列，梯脚共用一张整毯。试走页按 2.5 Tile 一格，布局改动后再运行同目录的 `plan.mjs`。`FacingDirection` 直接取角色四向姿态。直走时面向行进方向。斜走时，原本朝左或右就跟随左右分量，原本朝上或下就跟随上下分量。停步保持最后朝向。 |
| 渡口酒馆等距试走 | [Unity 独立场景](Assets/Scenes/FerryTavernIsometric.unity)、[交互试走](Art/FerryLanding/management-tilemap/isometric/index.html)、[亚瑟手绘素体与步态](Art/FerryLanding/management-tilemap/isometric/arthur.html)、[画面与格位、重建步骤](Art/FerryLanding/management-tilemap/isometric/等距大厅说明.md) | 2:1 等距 Tilemap。亚瑟八向行走，头肩与髋部站定时居中，停步保留最后一步朝向。八向待机按布局中的 `idleCycle` 播放[呼吸和眨眼](Art/FerryLanding/management-tilemap/isometric/Arthur-Breath.gif)。[正背面步行慢放](Art/FerryLanding/management-tilemap/isometric/Arthur-Walk.gif)可对照素体和穿靴时的落脚。H 切换发型，V 切换衣装，B 在四邻和八邻寻路间切换，G 显示格线，T 切换桌椅，R 归位。试装独立于正式角色和背包，Boot 仍进入原大厅。[三渲二对照](Art/FerryLanding/management-tilemap/isometric/arthur-3d.html)与[模型和烘焙说明](Art/FerryLanding/management-tilemap/isometric/Blender/README.md)对应 Unity 等距试验场景的默认角色。[网页版试跑](Art/FerryLanding/management-tilemap/isometric/run.html)与 Unity 的亚瑟、猎人和守卫共用底模及八向 16 帧步行和 16 帧奔跑。[三人逐帧对照](Art/FerryLanding/management-tilemap/isometric/trio.html)与[同屏实拍](Art/FerryLanding/management-tilemap/isometric/Unity-Trio-Run.gif)可检查动作。[三人转身与眨眼](Art/FerryLanding/management-tilemap/isometric/Unity-Trio-Turn.gif)和[五向近景](Art/FerryLanding/management-tilemap/isometric/Trio-Faces.png)可检查斜侧脸与须发遮挡。[三人正面母稿](Art/FerryLanding/management-tilemap/isometric/Blender/Blender-to-Game.png)保留独立眉毛、深色竖眼和米白眼白，面颊无红晕。相机固定，八向只旋转整副骨架，每步 45°。正面双眼同高，斜前方近低远高，侧脸自然遮挡。见[Blender 与游戏八向对照](Art/FerryLanding/management-tilemap/isometric/Blender/Blender-to-Game.gif)。[头部球面](Art/FerryLanding/management-tilemap/isometric/Blender/Head-Relief.png)仅鼻尖微凸、眼窝浅凹，脸颊和下巴沿用球体。用[有发和卸发对照](Art/FerryLanding/management-tilemap/isometric/Arthur-Head.png)检查左右斜前方的眼缘留白。Look 中立，Head 管头部动作，Blink 管眨眼。烘焙后用 CheckWardrobe.mjs 的 `--compare-features` 对照五官或 `--compare-looks` 对照全部搭配。[亚瑟试穿](Art/FerryLanding/management-tilemap/isometric/fitting.html)可并排对照马甲、猎装、甲衣，参见[Unity 试穿实拍](Art/FerryLanding/management-tilemap/isometric/Unity-Arthur-Fitting.gif)。三人各自按 H 换发型、J 换胡须、V 换衣装、K 还原，停步按 P 换人，R 只归位。运行时按同一帧叠画衣装身体、本人脸、胡须、头发及猎装前景，选装记录在 FerryIsometricLook。[分层烘焙](Art/FerryLanding/management-tilemap/isometric/Blender/BakeWardrobe.sh)和[组合检查](Art/FerryLanding/management-tilemap/isometric/Blender/CheckWardrobe.mjs)覆盖三张脸各 48 种搭配。移动时按住任一 Shift 加速，松开恢复。步行每轮 48 原图像素 / 704 毫秒，奔跑 72 / 512，按地面位移选帧。网页 index.html 不带参数时保留原 2D 版，Unity 在播放前取消 Ferry hall 的 Use Baked Arthur 可对照。交付前运行 [CheckArthur.py](Art/FerryLanding/management-tilemap/isometric/Blender/CheckArthur.py)，用[步行全帧](Art/FerryLanding/management-tilemap/isometric/Arthur-3D-Steps.png)与[奔跑全帧](Art/FerryLanding/management-tilemap/isometric/Arthur-3D-Run.png)核对手脚相位、支撑脚和大腿后摆，再在游戏尺寸检查风格与遮挡。历次造型只保留各阶段终稿，见[角色废稿](Art/美术废稿/角色/index.html)。 |
| 交易、来客与世界时钟 | [柜台 JSON](Assets/GameData/Trade/FerryTavern/scene.json)、[EntranceTradeView](Assets/Scripts/UI/Trade/EntranceTradeView.cs)、[TradeDeal](Assets/Scripts/Trade/Logic/TradeDeal.cs)、[GameManager](Assets/Scripts/Manager/GameManager.cs) | 柜台是大厅内的局部视角。界面做预览，`TryPlaceItem`、`TryComplete` 校验并提交物权、坐标及余额。自然时钟每现实 10 秒推进 1 游戏分钟。一次接待在离店或转入大厅时结算 5 分钟，首次确认鉴定另计 3 分钟。交互暂停用 `Clock.PauseNaturalTime()` 并在退出时释放。 |
| 物品、背包和穿戴 | [ItemDefinitionDataSO](Assets/Scripts/Item/Data/ItemDefinitionDataSO.cs)、[ItemDetails](Assets/Scripts/Item/Data/ItemDetails.cs)、[CharacterEquipment](Assets/Scripts/Character/Data/CharacterEquipment.cs) | 款式保存默认值，`CreateItem()` 创建带独立编号的实物。保留序列化字段 `qualityTier`＝品质、`quality`＝成色。8×6 背包与 12 穿戴格共用实物，通过 `TryEquipFromBackpack` / `TryMoveToBackpack` 整次换装。长短弓在左手 `OffHand`，右手 `MainHand` 可空置或装独立箭袋。 |
| 人物、成长、战斗 | [人物数据](Assets/Scripts/Character/Data)、[BattleManager](Assets/Scripts/Manager/BattleManager.cs)、[BattleSession](Assets/Scripts/Combat/Logic/BattleSession.cs) | 角色模板创建独立 `CharacterDetails`，本人保存装备、习得行动、六格准备、专精与外观。遭遇经 `TryBeginBattle` 校验并锁定，玩家／AI 用 `Submit` 提交申请，表现层读 `ActionResolved`。`SubmitFromController` 是未来权威端入口。 |
| 随身菜单、顶栏、物品卡 | [CharacterMenuView](Assets/Scripts/UI/Character/CharacterMenuView.cs)、[CharacterMenuSkin.asset](Assets/Resources/UI/CharacterMenuSkin.asset)、[Tooltip](Assets/Scripts/UI/Tooltip) | 菜单页在运行时创建。皮肤类型为 `MenuSkinDataSO`，实例按 `UI/CharacterMenuSkin` 加载。列表复用 [MenuScrollList.prefab](Assets/Prefabs/UI/Menu/MenuScrollList.prefab)。任务、设置、招式与魔法仍是预留页。物品悬停显示资料，Shift 展开；场景热点的操作教学留给教程。 |
| 随身地图 | [地图页](Assets/Scripts/UI/Map/WorldMapPageView.cs)、[城市绘图](Assets/Scripts/UI/Map/WorldMapCityGraphic.cs)、[地形绘图](Assets/Scripts/UI/Map/WorldMapTerrainGraphic.cs)、[地图数据](Assets/GameData/Map/HumanRealms/Atlas.json) | 地图页处理视口、图例筛选和题名避让。城镇几何使用相对城点的米制坐标。改名按城点 ID 更新[双语登记](Design/Maps/九国舆图/城市双语登记.json)，按[制图说明](Design/Maps/九国舆图/制图说明.md#复核城市题名)同步、导出并核对。 |

## 文件、命名与资源引用

- **脚本**　类型、方法、属性、C# 文件用 PascalCase，字段、参数、局部变量用 camelCase。可挂载组件与文件同名。Inspector 用 `[SerializeField] private`，对外读状态给只读属性。跨场景订阅在 `OnEnable` 注册、`OnDisable` 解除。
- **职责**　跨地点服务在 `Assets/Scripts/Manager`，在 `Persistent` 确定唯一创建者。系统使用 `Assets/Scripts/<系统>/Data`、`Logic`，界面在 `Assets/Scripts/UI/<功能>`，共用小工具在 `Assets/Scripts/Utilities`，编辑器工具在 `Assets/Editor/<系统>`。命名空间跟随邻近代码，如 人物数据用 `WyrmTavern.Characters`、外观用 `WyrmTavern.Character.Appearance`、战斗用 `WyrmTavern.Combat`，渡口既有逻辑用 `WyrmTavern.FerryLanding`。
- **配置**　新 ScriptableObject 类型用 `DataSO` 后缀。实例放 `Assets/GameData/<系统>/<地点或分类>`，复用组件组合放 `Assets/Prefabs/<系统>`。物品按一级分类建款式，Unity 入口为 `Assets > Create > Wyrm Tavern > Items`。分配稳定、唯一的 `definitionId`，填写图标、占格、重量、参考价和默认品质／成色。例如 [HunterJerkin.asset](Assets/GameData/Item/Equipment/HunterJerkin.asset) 对应 ID `expedition.hunter-jerkin`，柜台贴图键为 `leather-jerkin.png`。柜台 JSON 仍是独立演示配置；给柜台新增贴图或款式引用时，同步 `src` / `definitionId` 并重建入口大厅。
- **美术**　游戏实际引用的独立素材放 `Assets/Art`，按 `FerryTavern`、`Characters`、`UI` 分放。地图 Tile 资产在 [Assets/Tilemaps/Tiles](Assets/Tilemaps/Tiles)。仓库根 [Art/FerryLanding](Art/FerryLanding) 放母稿、生成器与评审图。移动或重命名 Unity 资产时携带原 `.meta`，另查 JSON 文件名键、切片引用及固定加载路径。物品切片包住可见像素、中心 Pivot，UI 用 `ItemIconLayout.Fit` 等比居中，占格单独配置。
- **角色换装**　从 [Chibi 源稿目录](Art/FerryLanding/humanoid-base/Source/Chibi) 的 `wardrobe-master.png` 和 `TavernGait/locomotion.json` 入手。创建、战斗和酒馆共用 `CharacterDetails.Appearance`，左向逐帧镜像右向。改母稿后在该目录用带 Pillow、NumPy 的 Python 3 依次运行 `prepare_layers.py`、`bake_motion.py`、`bind.py`，最后 `python3 bind.py --check`。产物进入 [Unity 图集](Assets/Art/Characters/HumanoidBase/Chibi) 和[外观部件](Assets/GameData/Character/Appearance/Chibi)。部件名沿用 `Body`、`Face`、`Outfit`、`Beard` 或 `Hair` 后缀。旧版角色方案已从项目清理。

## 改完怎样验收

| 改动范围 | 可复现的检查 |
| --- | --- |
| 地图、门或柜台 | 正式大厅用 `Tools > Wyrm Tavern > Rebuild Entrance View From Layout`。从 Boot 试走、开关门、核对遮挡，再试「点柜台 → 单买 15 金币皮甲 → 金币 100 变 85、货入下柜 → 点隔板回厅」。交付网页预览时，从根目录执行 `node Art/FerryLanding/management-tilemap/sync-preview-layout.mjs`。 |
| 随身地图 | 从 Boot 进酒馆，按 M 打开地图。初始视口核对九国旗及国名和群岛间的海水。逐级拉近，核对政治底色与旗的淡出、国界和地貌的衔接，再逐项切换四种图例并组合筛选。将指针对准蓝湖东岸的洛希，滚轮拉近到码头与石阶，再拖动、缩回和切页。宽屏与窄屏分别检查页边能拖到的岛屿和雪山。 |
| 战斗、物品、背包或换装 | 编辑模式运行 `Tools > Wyrm Tavern > Combat > 运行战斗回归测试`。穿戴拖拽另可在 Play 中从 `Persistent > GameManager` 的组件菜单选择「背包测试/加入猎人与守卫」。正式开局只有老板。 |
| 世界时间 | 编辑模式运行 `Tools > Wyrm Tavern > Time > 验证世界时钟`。批处理的两个独立入口分别是 `WyrmTavern.Combat.Editor.BattleRegressionSuite.Run` 与 `WyrmTavern.Calendar.Editor.WorldClockChecks.Run`，用 Unity 的 `-executeMethod` 指定对应方法。 |
| 角色动作或衣装 | 通过图集校验后，用 `Tools > Wyrm Tavern > Characters > 四向动作预览` 查看换腿、后脚离地、袖口和靴口，再到大厅默认缩放检查穿戴、卸下与跨角色混搭。 |

**验收基线**　2026-12-05 独立副本的联合回归为 109 个用例、1,780 项检查通过，世界时钟 12 项检查通过。2026-12-01 的既有大厅实测覆盖五套形象 × 四朝向 × 三种移动状态。新的改动按相关入口重验。

**识别旧资料**　当前 `Assets/Scenes` 只有 Boot、Persistent、FerryTavernEntranceView。早期试摆名和 `management-layout.json` 只用于历史对照。README、TODO 和 11 月策划稿里的整天闭店、旧角色形象等描述已有更新。开始编辑前看 `git status --short`，保留工作区已有修改与定稿清理。以后正式场景、资源入口或验收方法改变时，同步更新本页对应一行即可。
