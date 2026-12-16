# 中古尖塔海克斯符文 — 实现映射

设计稿来源：`e:\myprogram\tmod\docs\hex.md`。本文件只记录技术映射与实现状态，不替代设计稿。

## 已实现

| 设计稿 | 类 | 品级/标签 | 卡牌检查（升级：XX） | 技术落点 |
|---|---|---|---|---|
| 升级：猛毒 | `MhtUpgradeVirulent` | Gold / POISON | 牌组无猛毒也无狂毒 → 补 1 张猛毒 | `AfterObtained` + `AfterCardPlayed`；中毒走 `CreatureCmd.Damage`+`PowerCmd.Decrement`，疫病走 `PlaguePower.DealDamage`，灾厄走 `DoomPower.GetDoomedCreatures`/`DoomKill` |
| 傀儡 | `MhtVoodooPuppet` | Gold / SUMMON | — | `BeforeCombatStart` 复用巫毒傀儡卡的 `BattleFriendV1` 召唤流程；999 HP |
| 升级：瘟疫形态 | `MhtUpgradePlagueForm` | Prismatic / POISON | 牌组无瘟疫形态 → 补 1 张 | 获得时 `EnsureCardInDeck`；第一回合 `AfterPlayerTurnStart` 把抽牌/手牌/弃牌里的瘟疫形态移到 Play 并 `CardCmd.AutoPlay` |
| 升级：魔法匕首 | `MhtUpgradeMagicDagger` | Silver / STACKING | 牌组无魔法匕首 → 补 1 张 | 获得时 + 战斗开始时对牌组/战斗复制品 `RemoveKeyword(Exhaust)` + `AddKeyword(Innate)` |
| 升级：圣光护体 | `MhtUpgradeHolyLightWard` | Gold / SURVIVAL | 牌组无圣光护体 → 补 1 张 | 反射调用主模组 `GenericAura.Mark` + `PaladinKeywords.Aura`；战斗开始确保 `AuraManagerPower` |
| 大法师 | `MhtArchmage` | Prismatic / RESOURCE | —（设计为固定加 1 张） | 获得时 `AddCardToDeck<PrismaticMissile>`；战斗开始 `ApplyPower<WisdomPower>(2)` |
| 升级：博学 | `MhtUpgradeErudite` | Prismatic / OUTPUT | 牌组无博学 → 补 1 张 | 获得时 `EnsureCardInDeck`；`Erudite.IsPlayable` getter 窄补丁（持符文本放开手牌上限）；`ModifyDamageAdditive` 每张其他手牌 +{PerCard} |
| 升级：乱流 | `MhtUpgradeTurbulence` | Prismatic / OUTPUT | 牌组无乱流 → 补 1 张 | 获得时 `EnsureCardInDeck`；`AttackCommand.TargetingRandomOpponents` 前缀（ModelSource is Turbulence + 持符文 → `TargetingAllOpponents`）；`OnHoardRetainedAsync` 前后缀补上另一种守藏 |
| 学医救不了尖塔 | `MhtHerbalVitality` | Silver / STACKING | — | `SpiceLoadout.ResolveActive` 前缀返回空（药材失效，香囊仍保留）；`[SavedProperty]` 记录本局获得药材数，战斗开始给 3+计数 的 `StrengthPower`/`DexterityPower` |
| 我们的治疗 | `MhtOurHealing` | Gold / SURVIVAL | — | 战斗开始给全场 `RegenPower(2)`；`AfterCurrentHpChanged` delta>0 且非自己 → `CreatureCmd.Heal`，`_healing` 防递归 |
| 升级：？？ | `MhtUpgradeRandom` | Gold / RANDOM | — | 获得时反射 `HextechCatalog.GetAllRuneTypes`，筛类名含 Upgrade 的符文（排除神化本身与自身），`MhtRng.StableIndex` 抽 2 个 |
| 金钟罩 | `MhtGoldenBell` | Silver / SURVIVAL | — | 战斗开始 `TenacityPower(2)` |
| 盾戳爱好者 | `MhtShieldPokeLover` | Gold / SURVIVAL | — | 获得时加 2 张 `Riposte`；`AfterDamageReceived` 完全格挡且为敌人攻击 → 战斗内 `Riposte` 伤害 +1 |
| 你相信光吗 | `MhtBelieveInLight` | Gold / SURVIVAL | — | 战斗开始确保 `AuraManagerPower`；第一回合把抽牌/手牌/弃牌中的光环牌移到 Play 并 `CardCmd.AutoPlay` |
| 农垒 | `MhtFarmWall` | Gold / SURVIVAL | — | 战斗开始 `BarricadePower(1)` |
| 我的刀盾 | `MhtMyBladeShield` | Prismatic / STACKING | — | 正值荣耀走 `ModifyDamageMultiplicative` 加伤；负值荣耀走 `ModifyBlockMultiplicative` 加格挡 |
| 我们谁也别动手 | `MhtNobodyMove` | Prismatic / SURVIVAL | — | 获得时 2 `Riposte` + 1 `HolySmite`；每回合 `PlayerCmd.GainEnergy(1)` |
| 好多环啊 | `MhtSoManyRings` | Prismatic / STACKING | — | 战斗开始确保 `AuraManagerPower`；所有攻击牌 `MhtAura.Mark` + `Aura` + `Exhaust` |
| 学识之重 | `MhtWeightOfKnowledge` | Silver / DRAW | — | 战斗开始 `HandLimitPower(2)`；`BeforeSideTurnEnd` 玩家侧按手牌数对全体敌人 `Unpowered` 伤害 |
| 升级：幻象分身 | `MhtUpgradePhantomDouble` | Silver / SURVIVAL | 牌组无幻象分身 → 补 1 张 | `PhantomDouble.OnHoardRetainedAsync` postfix 替换返回 Task，等守藏跑完 → `GainBlock(5)` |
| 升级：魔法兔子 | `MhtUpgradeMagicRabbit` | Silver / DRAW | 牌组无魔法兔子 → 补 1 张 | `AfterCardPlayed` 判 `cardPlay.Card is MagicRabbit` → 抽 1 |
| 爱护有加 | `MhtCareForAll` | Gold / DRAW | — | `AfterPlayerTurnStart` 反射 `HoardEffects.HasHoardEffect/TriggerAsync`，逐张手牌主动触发一次 |
| 升级：陨星术 | `MhtUpgradeStarfall` | Gold / OUTPUT | 牌组无陨星术 → 补 1 张 | `Starfall.OnPlay` postfix 替换返回 Task，结算完后把 `StarfallPower` 的 `伤害 × 层数` 立即打出并移除 |

## 暂缓

| 设计稿 | 原因 / 需要的技术 |
|---|---|
| 消亡 | 主模组当前没有名字为“消亡”的 power/卡牌/本地化词条，设计语义未定，暂不实现 |
| 升级：圣光护体以外的主模组 card-source 类设计 | 按「升级：契约终结」模式逐条评估：能公开钩子就钩子，必须改卡牌行为时用带持符文守卫的窄 Harmony 补丁 |

## 图鉴分组

`MhtCollectionHooks` 在遗物图鉴的 **Starter** 分类下补一个父栏 `MHT_RUNES_SUBCATEGORY`（中古尖塔海克斯），下面挂五栏 `MHT_CHARACTER.*`（瘟疫医生/吟游诗人/盗贼/圣骑士/学者）。复用 Hextech 同款 `NRelicCollectionCategory` 私有成员反射：
- `_headerLabel` / `_subCategories` / `CreateForSubcategory` / `LoadSubcategory`；
- 每栏只放对应角色的 `MhtRuneRegistry` 符文（当前没有符文的角色暂为空栏，后续自动填充）；
- 玩家未见过/未解锁的符文也会加入 `seenRelics` / `allUnlockedRelics`，保证图鉴可见；
- 退出再进入图鉴时，先把旧栏从 `_subCategories` 和节点树摘掉，再整组重建，避免“栏在但里面空了/整栏消失”；
- 原版会把所有 Starter 遗物先按标题塞进 `collection._relics`，导致左右箭头浏览顺序插进海克斯本体；加载完后把我们符文从 `_relics` 抽掉，再按“角色→品级→Order”连续追加，保证魔法匕首的下一个是大法师。

## Loadout 遗物箱兼容

`MhtLoadoutCompat` 软补丁（不引用 `Loadout.dll`，没装就跳过）：
- 反射 `Loadout.PanelItems.LoadoutBag.GetRelicGroupKey/GetRelicGroupHeader`；
- 我们的符文映射到 `relic:hextech:character:MHT_<角色>`，Loadout 会把未知分组追加在所有已知分组之后；
- 动态生成精确签名的 postfix（`ref SelectGroupHeader`）提供自定义标题，避免 Harmony `ref object` 的引用返回类型问题。

## 图标稀有度

Hextech 的图标分白银/黄金/棱彩三套视觉；从 `HextechPlayerRuneRegistry` 的“run 类 → 品级”表反查同名图标，确保选的图标和符文品级一致。当前映射：

| 符文 | 品级 | 图标 | 图标来源类 |
|---|---|---|---|
| 升级：魔法匕首 | Silver | `sweepingBladeRune` | `SweepingBladeRune` (Silver) |
| 升级：猛毒 | Gold | `snakebiteUpgradeRune` | `SnakebiteUpgradeRune` (Gold) |
| 傀儡 | Gold | `summonForthRune` | `SummonForthRune` (Gold) |
| 升级：圣光护体 | Gold | `divineInterventionRune` | `DivineInterventionRune` (Gold) |
| 升级：瘟疫形态 | Prismatic | `finalFormRune` | `FinalFormRune` (Prismatic) |
| 大法师 | Prismatic | `eurekaRune` | `EurekaRune` (Prismatic) |
| 升级：博学 | Prismatic | `precisionCognitionRune` | `PrecisionCognitionRune` (Prismatic) |
| 升级：乱流 | Prismatic | `corrosiveWaveUpgradeRune` | `CorrosiveWaveUpgradeRune` (Prismatic) |
| 学医救不了尖塔 | Silver | `firstAidKitRune` | `FirstAidKitRune` (Silver) |
| 我们的治疗 | Gold | `ourHealingRune` | `OurHealingRune` (Gold) |
| 升级：？？ | Gold | `goodLuckRune` | `GoodLuckRune` (Gold) |
| 金钟罩 | Silver | `powerShieldRune` | `PowerShieldRune` (Silver) |
| 盾戳爱好者 | Gold | `scaredStiffRune` | `ScaredStiffRune` (Gold) |
| 你相信光吗 | Gold | `enlightenmentRune` | `EnlightenmentRune` (Gold) |
| 农垒 | Gold | `tanksShieldRune` | `TanksShieldRune` (Gold) |
| 我的刀盾 | Prismatic | `masterOfDualityRune` | `MasterOfDualityRune` (Prismatic) |
| 我们谁也别动手 | Prismatic | `cantTouchThisRune` | `CantTouchThisRune` (Prismatic) |
| 好多环啊 | Prismatic | `circleOfDeathRune` | `CircleOfDeathRune` (Prismatic) |
| 学识之重 | Silver | `mindToMatterRune` | `MindToMatterRune` (Silver) |
| 升级：幻象分身 | Silver | `nowYouSeeMeRune` | `NowYouSeeMeRune` (Silver) |
| 升级：魔法兔子 | Silver | `pluckRune` | `PluckRune` (Silver) |
| 爱护有加 | Gold | `allForYouRune` | `AllForYouRune` (Gold) |
| 升级：陨星术 | Gold | `fallingStarUpgradeRune` | `FallingStarUpgradeRune` (Gold) |

## 实现口径

- 「升级：XX」获得时先检查牌组；没有对应牌才补 1 张（不是无条件复制）。
- 「升级：XX」的**描述只写效果**，不写“获得时补牌”和额外机制解释；目标卡用 `ExtraHoverTips` 的 `HoverTipFactory.FromCard<T>()` 贴在符文旁边（和 Hextech「升级：双重释放/回响形态」同款）。
- 不引入 `[SavedProperty]`；「每场一次/每回合一次」用战斗内 bool，`OnCombatStart`/`OnCombatEnd` 重置。
- 符文效果统一经 `MhtRuneBase` 的 sealed 钩子分发，异常只记日志。
- 角色限制由 `isAvailableForPlayer`（`player.Character.Id.Entry`）完成；`SetPlayerRuneCharacter` 只影响权重。
- 必须改卡牌自身行为的「升级：XX」按 Hextech `PactsEndUpgradeRune` 的同一模式：窄 Harmony 补丁 + `Owner.GetRelic<符文>()` 守卫，只有持有对应符文时才改变卡牌行为；补丁由 `MhtPatcher` 逐类 try/catch 应用。

## 2026-12-10 第二批（设计稿更新，共 70 枚）

### 新增基类钩子（MhtRuneBase）
- `BeforeCombatStartLate`：等遗物改完荣耀上下限后再读。
- `BeforeHandDraw`：开局抽牌前把手牌/带保留的牌放进手牌。
- `AfterPlayerTurnStartLate`：形态类自动打出的安全时机。
- `TryModifyEnergyCostInCombat`：按卡减费（Relic 监听，不写 Harmony）。

### 关键技术点
- 消亡 = 本体 `DemisePower`；`OnPowerAmountChanged` 对敌方减益追加 3 层。
- 尾音：Harmony 包 `BardCard.TriggerMelody`，强制 Finale 并按每 tick 力量值（1/2）补敏捷。
- 完美谢幕：`HasFixedCost` postfix false + 跳过 `TryModifyEnergyCostInCombatLate` 的钉费。
- 司凤音乐：本地 `AddKeyword(Melody)`（全局关键词不触发抽到自动打出）。
- 凌迟队友：用本体 `SoulsPower`（灵魂之力）附魔（“遗忘之魂附魔”不存在）。
- 升级：加花：prefix 替换 `Fill.OnPlay`，选 0..999999999 张，乐曲牌进抽牌堆。
- 你看又唱：`AfterAutoPostPlayPhaseEntered` 造 Chorus+ 并 AutoPlay（X 取当前能量）。
- 南庭的钥匙：`IsUpbeat/IsDownbeat/IsFinale` postfix + `TriggerMelody` prefix 双保险。
- 随机应变：`MhtChoiceEcho` 捕获三选一候选/结果，Transform 后把未选两张 `CreateDupe` 自动打出。
- 手法：prefix 替换 `Technique.OnPlay`，池换成千面的先古非黑池。
- 千姿百态：`ModelDb.AllCards` 中 `Type == Power && Name.EndsWith("Form")`，每回合三选一 AutoPlay。
- 九面骰：`AccessTools.FieldRefAccess` 把 `_playsSinceRoll` 起始值 +1（需求 9→8→…）。
- 学医救不了尖塔：`[SavedProperty] StS2Mod_HerbsGained` + `SpiceLoadout.AddOwned` postfix；`SpiceLoadout.ResolveActive` 前缀返回空让药材失效（不拆香囊，掉落/调香照常）；战斗开始给 3+计数 力量/敏捷。
- 站中间串两边：`SpiceLoadout.ResolveActive` postfix 追加左侧 ActiveSpice。
- 尝百草：patch `PoisonPower.Trigger` 与 `PlaguePower.DealDamage`，治疗代替伤害。
- 容嬷嬷：`CardCmd.Transform` 批量把攻击牌变连续戳击；OnCardPlayed 把熟练 tick 同步给所有副本。
- 魔法石：`CardModel.MaxUpgradeLevel` getter patch（持符文/读档期放开 999）+ OnUpgrade 补智慧 + 守藏 prefix 改虚弱层数 + `FromSerializable` 深度守卫。
- 魔弹术：`ScholarCard.WisdomOf` postfix +3（同时影响魔爆术费用）。
- 只会集中冰：`BeforeHandDraw` 造积累经验 + 带保留的充能法球入手。
- 这集神了：神化 + 微型大炮/城堡。
- 全知/天神/暗影/合奏形态：`MhtAutoPlayFormRune<TCard>` 统一首个回合自动打出。
- 环字辈：移除旧的 Exhaust 附加；`AfterCardEnteredCombat` 覆盖战斗中生成的攻击牌。

### 2026-12-10 香料互通（主模组 SpiceInterop）
- 我不是药神（`MhtNotMedicineGod`，瘟疫医生/棱彩 18）：`RegisterSlotBonusProvider` +3 槽、`RegisterBossEquipCapProvider` +2（共 3 件）、获得时 `GrantFreeBlends(3)` + 稳定随机 3 个药材（`MhtRng.StableIndex`）。
- 贤者之石（`MhtPhilosophersStone`，瘟疫医生/棱彩 20）：`RegisterActiveSpiceContributor` 把收藏中未装备、且档位可用的药材作为 `ActiveSpice(..., SkipEquipGate: true)` 追加；不新建 SpiceModel，千足虫无法复制。
- 注册在 `MhtSpiceInterop.Initialize()`（MainFile 初始化时调用）；provider/contributor 全部是只读纯函数，多人两端结果一致。
- manifest 的 StS2ModBeta 最低版本提升到 5.4.9（SpiceInterop 首次出现）。

### 其他裁定
- 千姿百态池 = 所有 Power 且类名以 Form 结尾（含本体）。
- 尾音敏捷 = 与力量一致（尾音 1、尾音+ 2），每个 tick 一次。
- 凌迟队友 = 灵魂之力附魔。

### 贤者之石的药材图鉴条目（2026-12-10）
- 新增展示用 `SpiceModel`：`MhtPhilosophersStoneSpice`（`[CustomID("philosophers_stone")]`），不参与掉落/装备，只让主模组药材图鉴自动多一行。
- 图标：`arts/贤者之石.png` → `MedievalHextech/images/spices/philosophers_stone.png`；主模组 `SpiceModel.TryLoadIcon` 只查 `res://StS2Mod/images/spices`，用 Harmony postfix 改为加载本包 pck 里的图标。
- 文案：本包新增 `localization/{zhs,eng}/spices.json`：`philosophers_stone.title/.effect/.source`；来源行在 `HerbCodexScreen.Select` postfix 里追加「来自海克斯符文：贤者之石」。
- pck 导出前增加 `Godot --headless --import` 目标，确保新 PNG 的 `.import/.ctex` 进包。
