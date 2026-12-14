# 渡口酒馆 · 三人共用底模与动作

[亚瑟试装](../fitting.html) · [Unity 试穿实拍](../Unity-Arthur-Fitting.gif) · [进酒馆试跑](../run.html) · [三人同屏实拍](../Unity-Trio-Run.gif) · [三人八向逐帧](../trio.html) · [亚瑟八向逐帧](../arthur-3d.html) · [角色废稿](../../../../美术废稿/角色/index.html)

三人使用同一个 [ArthurModel.py](ArthurModel.py) 构建底模、18 根骨骼及全部动作关键帧。服装和脸部由各自的脚本调整。三份 Blender 文件可分别编辑，公共动作改动应回到生成脚本，避免三份文件逐渐偏离。

| 角色 | 保留的造型 | 模型及预览 |
| --- | --- | --- |
| 亚瑟 | 栗发、卷袖、酒红马甲与铜扣 | [模型](Arthur.blend) · [站姿](../Arthur-3D-Turn.png) · [跑步](../Arthur-3D-Run.png) |
| 猎人 | 束发、颏下短须、绿色披肩、皮革斜带与背囊 | [脚本](Hunter.py) · [模型](Hunter.blend) · [站姿](../Hunter-3D-Turn.png) · [跑步](../Hunter-3D-Run.png) |
| 守卫 | 秃顶银发、灰白髭须、钢蓝甲衣、铜肩甲和红腰带 | [脚本](Guard.py) · [模型](Guard.blend) · [站姿](../Guard-3D-Turn.png) · [跑步](../Guard-3D-Run.png) |

[三人同步动作](../Trio-Gaits.gif)从左到右依次为守卫、亚瑟和猎人。进入酒馆后，按 P 切换所操控的人，按住任一 Shift 奔跑，松开恢复步行。三人各自保留搭配。H 循环换发型，J 换胡须，V 换衣装，K 恢复当前角色的原装。R 归位并选中亚瑟。

在[试装页](../fitting.html)直接比较同一个亚瑟穿马甲、猎装和甲衣。点击一列可以单独换装、选朝向、逐帧走跑并将搭配带入酒馆。可查看[三套站姿](../Arthur-Wardrobe.png)、[八向走跑动图](../Arthur-Wardrobe.gif)与[三人五向近景](../Trio-Faces.png)。

对照 Never’s End 的[酒馆](https://www.neversendgame.com/press-kit/assets/en/Tavern_PC_EN.png)、[商店](https://www.neversendgame.com/press-kit/assets/en/GeneralStore_PC_EN.png)和[开发者美术分享](https://www.hypersect.com/gdc2026/GDC_2026_NeversEnd.pdf)，将亮部聚在发束顶部，收窄眼睛和铜扣高光，压低背光处的饱和度，给发际、下巴和衣领留出一至两像素投影。模型、材质、骨架和动作由本项目制作。

跑步轮廓参考了 [Never’s End 的 Explore the world 实机段落](https://www.neversendgame.com/#gallery)及[游戏角色步行、慢跑和冲刺的三视角演示](https://www.youtube.com/watch?v=HRdB5wS4Of8&t=5s)。重点看髋部经过支撑脚后，后腿能否先伸展再屈膝。下表为本项目骨架测量值。角度以从髋向下的竖线为零，正值向前。可在[奔跑全帧](../Arthur-3D-Run.png)逐帧检查后蹬。

| 跑步 | 最大前摆 | 最大后摆 | 每轮每侧大腿在髋后方的帧数 |
| --- | --- | --- | --- |
| 上版 | 59.89° | 2.52° | 2 / 16 |
| 本版 | 42.37° | 22.18° | 6 / 16 |

## 查看模型

[正面母稿与游戏效果](Blender-to-Game.png)和[八向旋转对照](Blender-to-Game.gif)中，每组左边是 Blender 第 1 帧相机渲染，右边是同一姿势的游戏分层图。原生像素网格、色阶归并和描边在导出时生成。

在 Blender 中打开 [Arthur.blend](Arthur.blend)。三份模型默认使用正交相机和材质预览。用鼠标中键拖动可离开相机视角，按小键盘 0 返回。第 1 帧是站姿，第 2 至 17 帧是步行，第 18 至 19 帧是眨眼，第 20 至 24 帧是吸气，第 25 至 40 帧是奔跑。默认循环奔跑，帧率为 32 / 1.024。单独预览步行时，播放范围设为 2 至 17，帧率设为 25 / 1.1。按 F12 查看当前相机渲染，参见[亚瑟](Arthur-Render.png)、[猎人](Hunter-Render.png)与[守卫](Guard-Render.png)。

- 三份母稿都从正面打开。在物体模式选中 01 Controls 中的 Arthur 骨架对象，按 R、Z、45、回车转向右下，再转 45° 为右侧。固定相机，每次围绕 Z 轴旋转整副骨架。回到 0° 检查正面。
- 八个方向共用一套几何、表情和姿势。正面双眼等高，斜前方远眼略高、略窄，侧面由头部本身遮挡远眼。摄像机、眼睛、嘴线和头部相对躯干的角度都不随朝向另作调整。
- [GameView.py](GameView.py) 统一记录图集八行的角度。它只给两片米白眼白添加闭眼遮罩，驱动器读取 Blink 的缩放。Look 保持中立。制作新动作时用 Head 控制头部，用 Blink 控制眨眼。复制现有动作后保留第 1 至 40 帧作为试装和步态基准。战斗动作和新体型尚未制作。
- 在大纲视图切换 03 Chestnut 和 10 Beard 可分别查看头发和胡须。猎人的短须和守卫的银须都放在 10 Beard。02 Face 保存本人的五官，卸下胡须后仍有独立的嘴线。三人切换素体时隐藏 04 Doublet 和 07 Boots，启用 09 Base。视口和渲染的可见性需同步切换。守卫的手套归 04，素手归 09，二者共用网格和关节，手套材质在物体层覆盖。
- 跨人物转移衣装时，将父级和 Armature 修改器一并指向目标骨架，保留本地变换与顶点组。整张脸跨人物复用时，左右眼白的闭眼遮罩驱动器也需指向目标骨架。切换原骨架方向验证部件已独立。
- [头部底模](Head-Relief.png)是半径 27 厘米的球体，只有鼻尖和眼窝改变了球面。眉眼与嘴线贴合这张曲面。五官的形状和深度在正面母稿中统一调整。身体主要采用分件绑定，裤腰到膝盖之间混合骨盆与大腿权重，避免抬腿穿过衣摆。试装仅限等距试验场景和评审页面，尚未接入正式背包、装备、存档或战斗动作。
- 左脚在第 2 帧以脚跟着地，第 6 帧身体经过支撑脚上方，第 10 帧过渡到前掌蹬地，右脚开始支撑。两腿相差半个周期。根据鞋底位置和脚踝目标反解髋膝角，选择膝盖朝前的解。肩带动大臂，肘和腕分别滞后，同侧手脚反向摆动。
- 奔跑在第 25 帧左脚接地，第 30 帧前掌蹬地，第 31、32 帧腾空，第 33 帧换右脚落地。身体前倾，前臂回收，手腕随动。两脚支撑期分别为 6 帧，回收时脚尖先向下再回正。

## 交付前检查

1. 在 Blender 正侧面播放整轮，再到[走跑对照页](../arthur-3d.html)切换到侧面并逐帧检查。看支撑脚跟地面的相对位置、迈腿和摆臂方向，以及末帧回首帧时的连续性。用下方的 `CheckArthur.py` 读取变形后的骨骼、靴底和裸足网格，检查膝肘角度、左右相位和支撑期脚滑。模型单位与步幅用于这套 Q 版造型。
2. 在[八向站姿](../Arthur-3D-Turn.png)检查球形头部、发际、眉眼、下巴和肩颈。对照[步行全帧](../Arthur-3D-Steps.png)和[跑步全帧](../Arthur-3D-Run.png)复查前后手、指节、袖口、腰包、衣摆与膝盖，确认头发和眼睛的高光没有逐帧跳变。每个方向两行，前一行是第 1 至 8 帧，后一行是第 9 至 16 帧。
3. 对照原稿和酒馆实景，按 H、J、V 逐件更换和卸下，正背面看脚的交替，斜侧面看手脚与服饰遮挡。按实际尺寸看深浅色块、清晰硬边与中世纪卡通像素风格是否一致。进入酒馆测试按住 Shift、途中松开、转向、停步及换装。对照[三人同步动作](../Trio-Gaits.gif)、[三人近景](../Unity-Trio.png)和[三人轮流奔跑](../Unity-Trio-Run.gif)。

4. 运行下方的 [CheckHallGait.mjs](CheckHallGait.mjs)，检查 32,768 个按键切换时机。重点检查一轮结束前的最后半帧，画面已轮到下一只脚时要按这一帧选支撑脚。

模型检查测量同一只靴底在支撑期相邻两帧的位移残差。当前步行为每帧最多 0.042 模型厘米，奔跑为 0.049 模型厘米。切换检查另算两张图集中最接近的支撑姿势，沿行进方向的最大差值是 2.25 原图像素，按 0.75 比例约为 1.69 地面像素。这两项均为计算结果，检查实际观感时同时看[酒馆试跑](../run.html)。

## 图集

游戏图集位于 [IsometricStudy](../../../../../Assets/Art/FerryTavern/IsometricStudy)。当前使用 13 个部件，每个部件有待机与步行图集和带 Run 后缀的奔跑图集，共 26 张。Unity 的 [FerryIsometricLook](../../../../../Assets/Scripts/Map/Data/FerryIsometricLook.cs) 和网页的 [arthur-study.js](../arthur-study.js) 都按以下顺序组合。每人共 4 × 3 × 4 = 48 种搭配。

| 层级 | 图集 | 切换时的约束 |
| --- | --- | --- |
| 0 | BodyBase、BodyArthur、BodyHunter、BodyGuard | 素体、马甲、猎装、守卫甲各自带配套手臂、手、裤腿、鞋和脖颈。换长袖时只显示对应的手臂。 |
| 1 | FaceArthur、FaceHunter、FaceGuard | 脸、眉毛、耳饰和眨眼跟随角色身份。 |
| 2 | 无、BeardHunter、BeardGuard | 银须覆盖原生嘴线，卸下时恢复本人表情。 |
| 3 | 无、HairArthur、HairHunter、HairGuard | 用面部几何体判断前后，图集中只保留发束和发饰。 |
| 4 | OverlayHunter | 仅穿猎装时启用，箭袋在对应角度露出前景，转到正面后该层为空。 |

五层共用同一帧、同一锚点和整体排序。换装不切断当前步幅。Unity 运行时以每位角色的 SortingGroup 按脚底位置排序。编辑器脚本若要在同一帧内连续换装并强制相机拍图，拍摄前调用 SortingGroup.UpdateAllSortingGroups()，以便读取当前层序。

步行图集 2688 × 1152 像素，24 列、8 行。奔跑图集 1792 × 1152 像素，16 列、8 行。单帧均为 112 × 144。行从上到下依次为左下、左上、右上、右下、正面、左、背面、右。步行图集第 0 列站定，第 1 至 16 列行走，17、18 列眨眼，19 至 23 列吸气。奔跑图集第 0 至 15 列为完整一轮，含左右脚各一步。Unity 使用 20 PPU、Max Size 4096，整图按 Point、无 mipmap、无压缩导入，运行时切片锚点距左 56、距底 12，显示比例 0.75。

复用大厅的 idleCycle 时，仅对待机的非零列加 8，并且只在待机分支屏蔽背向眨眼。原来的眨眼列号 9、10 已用于步行。Unity 和网页均按地面距离播放，步行每轮 48 原图像素、704 毫秒，奔跑每轮 72 原图像素、512 毫秒。步行支撑脚经历 8 段位移，跑步经历 5 段，切换时对齐同一侧支撑脚与髋部的前后距离。在空中松键时衔接下一只脚接地。原 2D 角色右脚先行，对照页将其相位错开半轮。

相机俯角 30°，水平和纵深的投影比例为 2 比 1。正面对应骨架 Z 轴 0°。烘焙时按图集行序旋转整副骨架，头部和四肢都保留动作本身的位移。每个输出像素对应 5 × 5 个采样点，取材质色阶中的主色，外轮廓按光照和材质补一像素色线。瞳孔高光从模型实际投影到深色眼部的采样点中选取。像素图集使用完全透明或完全不透明的像素。

## 脸部轮廓与五官

[三人正脸](Blender-to-Game.png)与[亚瑟五向近景](../Arthur-Head.png)可核对眉眼和脸部轮廓。三人保留独立眉毛、深色竖眼、米白眼白、琥珀色虹膜和单点高光。为给斜前方的远眼留出肤色，正面模型上两眼中心各内收 1.15 厘米、上移 0.5 厘米，调整了眼白宽度和各层厚度。第 18 帧半闭眼，第 19 帧闭眼。[八向连排](../Trio-Eight.png)与[转身动图](../Trio-Turn.gif)可查看三人的透视变化。

[Unity 实际尺寸](../Unity-Trio-Scale.png)与[酒馆转身](../Unity-Trio-Turn.gif)可核对眼白、发际和胡须。三人左右斜前各 40 帧的原图中，远眼外侧到描边之间逐行至少有 1 像素肤色。酒馆 0.75 倍点采样有时会跳过这一列、眼白或高光，斜向闭眼线也可能只剩一个点。

第 19 帧闭眼时，眼睛各层随 Blink 骨骼压成细线。[导出程序](PackArthur.mjs)合并这些材质的采样覆盖率，在脸内保留实际投影出的眼睑线。[组合检查](CheckWardrobe.mjs)核对各方向可见的眼睑数量和宽度。

[FaceSurface.py](FaceSurface.py) 用同一个 relief 函数生成 Cheeks 前半球的起伏以及承托五官的曲面。沿模型前后轴，鼻尖向外最多 1.48 厘米，两侧眼窝向内最多 1.39 厘米。其余顶点保留球面，不使用轮廓形态键。调整模型后先用 [CheckArthur.py](CheckArthur.py) 检查半径和八向旋转，再看[带发与卸发五向对照](../Arthur-Head.png)。检查斜前方时，逐行查看远眼外侧和脸部描边之间是否至少有一个像素的肤色。纯侧面检查近眼的眼白与高光。

## 从编辑后的模型重新烘焙

在仓库根目录运行以下命令。脚本读取三份现有模型，在临时目录复用同一套高分辨率采样缓冲。默认使用 macOS 应用目录下的 Blender，也可用 BLENDER 指定可执行文件。

```sh
studio=Art/FerryLanding/management-tilemap/isometric/Blender
sh "$studio/BakeWardrobe.sh"
```

[烘焙脚本](BakeWardrobe.sh)先检查骨架和走跑切换，再执行 [BakeArthur.py](BakeArthur.py) 与 [PackArthur.mjs](PackArthur.mjs)。[组合检查](CheckWardrobe.mjs)检查眼白、斜前方眼缘间距、高光数量、须发遮眼、银须下的嘴线、图集边缘和领口。仅在临时目录使用 `--seal` 补齐八邻都被包围的单像素缝隙。最后重新组合三份默认外观，输出 [评审图](ReviewPlates.mjs)。检查通过后用 sheets 目录里的 PNG 更新同名文件，保留原 .meta。用 review 目录更新等距大厅里的站姿与动作评审图。仅验证现有 26 张部件图集时运行以下命令。

```sh
node "$studio/CheckWardrobe.mjs" Assets/Art/FerryTavern/IsometricStudy
```

将 `stage` 设为烘焙脚本打印出的临时目录。只改轮廓时使用第一条命令检查五官。调整母稿预览、绑定或制作工具时使用第二条命令，逐一比较新旧图集中每种搭配的可见像素。底层被所有搭配遮住的差异会单独计数。

```sh
node "$studio/CheckWardrobe.mjs" "$stage/sheets" --compare-features Assets/Art/FerryTavern/IsometricStudy
node "$studio/CheckWardrobe.mjs" "$stage/sheets" --compare-looks Assets/Art/FerryTavern/IsometricStudy
```

[ArthurModel.py](ArthurModel.py) 可在空白后台进程重建初始模型。手动修模后请直接烘焙编辑过的 .blend。若要核对初始模型，在上面的环境中运行以下命令，输出到另一份文件。

```sh
blender=/Applications/Blender.app/Contents/MacOS/Blender
stage=$(mktemp -d)
for model in Arthur Hunter Guard
do
  "$blender" --background --factory-startup --python-exit-code 1 \
    -P "$studio/ArthurModel.py" -- "$stage/$model-Seed.blend" --character "$model" || exit 1
done
```
