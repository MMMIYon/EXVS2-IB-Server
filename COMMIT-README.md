# 本次提交说明（Snow 视觉风格迁移 · 贴纸与账号资料）

基准提交：`0d2425e`（2026-12-11 10:21「备份」）
变更规模：50 项（42 个修改 + 8 个新增），主要集中在前端页面/组件，附带一个数据库迁移。

---

## 一、本次重做的页面

### 1. 账号资料 `/Cards/Profile/{ChipId}`（重写）

按官方（Snow）版式整体重做：

- 玩家卡：偏好机体 infocard 大图 + 渐变罩、玩家名、等级底板 + 徽章、单人/组队 class 图标、`总战 / 胜场 / 胜率`、称号、偏好机体名 + 熟练度条
- 顶部按钮：**账号资料设置**（跳改名页）+ **复制玩家ID**（`navigator.clipboard`，复制成功提示）
- **移除退出登录按钮**
- 新增「队伍情报」区块（读 `/ui/team/getTeams`，展示队名 / 搭档 / 点数）
- 数据来源：`getBasicDisplayProfile`、`getPlayerLevelProfile`、`getBattleSummary`、`getAllFavouriteMs`、`getTeams`

### 2. 玩家贴纸（新增入口 + 编辑器重写）

- 个性化设置里原本的「预设贴纸」「机体贴纸」两个入口 **合并为一个「玩家贴纸」**（`/Cards/Customize/{ChipId}/stickers`）
- 新增贴纸入口页 `CustomizeStickerHub`：偏好机体 18 个槽位（主 + 副1~副17）+ 通用贴纸
- 新增编辑器 `StickerEditor`：
  - 布局 A / B / C，切换后自动联动驾驶员样式（见下）
  - 页签：机体 / 驾驶员 / 特效 / 背景 / 副背景 / 标签
  - 合成预览 + **全屏大图**（点预览或「全屏显示」显示拼接后的整张图）
  - 按钮：决定 / 全屏显示 / 还原 / 重置
  - 布局 A 下驾驶员、副背景页签锁定；布局 C 才启用 Ex（觉醒特写）
- 新增合成层组件 `StickerPreview`：背景 → 边框 → 机体/驾驶员 → 特效 → 标签/玩家名/熟练度

### 3. 贴纸图层规则（与官方 CSS 对齐）

| 布局 | 机体 | 驾驶员 | 副背景 |
|---|---|---|---|
| A | `left:0` + `ms-sticker-img` 轮廓 | 不显示 | 不显示 |
| B | `left:-11.5%` + `ms-sticker-pilot-img` | `pilot-sticker-img`（`48.2% / 16% / 62.5%×74%`） | `bg-sticker-pilot-img` |
| C（Ex） | `left:-15.64%` + `ms-ex-sticker-img` | `ex-sticker-img`（`48.32% / 10.2% / 45.5%×79.6%`）+ `cut_in` 图纸 | `bg-sticker-ex-img` |

- 布局 C = Ex：进入 C 时自动使用 `images/pilots/cut_in/...` 并把 `CutinImageUseFlag` 置 1；A/B 用普通驾驶员
- 贴纸标签已接入真实数据：`getBattleSummary` 提供总战/胜场/胜率/伤害/击破/十连/无伤/EX 伤害、机体战绩、单人/组队段位
- 单人/组队排位标签只显示 `images/class/{ClassId}_{Grade}.webp`，不加底板
- 0 号资源视为有效项（0 号机体姿势、0 号驾驶员、0 号背景均为默认资源，不是「无」）
- 熟练度由战绩汇总的 `MasteryPoint` 换算

### 4. 一般情报 / 服装类页面（官方样式）

- `CustomizeGeneralInfo`：+766 行，按官方样式重做
- `CustomizeMsCostume`、`CustomizeMsSkin`、`CustomizeNaviInfo`：分别 +208 / +202 / +304，同样重做
- 新增 `BgmPickerPanel` 与改版 `ChangeSingleBgmDialog`（筛选 + 分页）

### 5. 战绩 / 机体详情（图片路径迁移）

- `ViewCardSection`、`ViewCardMobileSuit`、`MobileSuitUsages`：`mobile_suits/*` → `mobilesuit/{id}_0`，`cost/*` → `common/cost/*`，熟练度 → `mobilesuit/mastery/*`
- 段位板改为 `images/class/{tier}_{grade}.webp`
- `OfficialPlayerLevel`：等级显示简化为 `player_level/{等级}.webp` + `badge/{BadgeId}`

---

## 二、服务端

- `MobileSuitSticker` 新增 `BasePanelId`（贴纸布局），用于保存/回显布局 A/B/C
- 迁移：`20261211193155_AddMsStickerBasePanelId`（`exvs2ob_ms_sticker` 加列，默认 0）
- `StickerDtoMapping`、`UpsertMobileSuitStickersCommand` 读写该字段
- 修正「觉醒特写保存后被重置」：`CutinImageUseFlag` 不再与 `PilotImageDispFlag` 做 AND

## 三、样式与资源

- 新增 `wwwroot/css/site-nav.css`（贴纸合成与编辑器样式，约 1600 行）
- 新增 `wwwroot/assets/{index-DSR-tNjk, sticker-desktop, effect-archive}.css`（Snow 基础样式）
- `index.html` 引入上述样式；`MainLayout` 增加 `.gradation-ani` 渐变背景层
- 6 个 `Resource*.resx` 补充贴纸、资料页文案（中/繁/日/英）
- 偏好机体槽位上限 `FavouriteMobileSuitLimits.MaxCount = 18`

---

## 四、验证情况

- `WebUIInfinite.Client` 与 `Server-Infinite` 均编译通过（Debug）
- 在 Snow 数据库上启动验证：
  - 账号资料页：名字 / ID / 606 战 253 胜 41.75% / 称号 / Ξ高达 / 段位图标 / 「EXTREME TEAM · 羅馬三度落可」均正常
  - 贴纸页：布局 A/B/C 切换、布局保存回显、驾驶员（普通 / Ex）、副背景、标签数值、全屏合成图正常
  - 静态资源 200：`sticker_border1.png`、`poses/244_0.webp`、`pilots/cut_in/244_1.webp`、`css/site-nav.css`

## 五、注意事项

- 图片资源（`wwwroot/images`）不在本仓库，另行打包；本次已同步到本地运行目录但未纳入版本控制
- 布局 C 的驾驶员与副背景使用官方 Ex 数值，与布局 B 是两套独立几何
- 数据库迁移会在启动时自动应用，升级前建议备份 `ServerInfinite.db`
