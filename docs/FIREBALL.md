# 火遁（0.1.6）

按 `R`（可在 cfg 改）朝角色面朝方向发射一颗球体，碰到任意物体/角色后爆开：

- 爆点出现爆炸效果；
- 对半径内（默认 4m）的老师施加可配置眩晕（默认 3 秒）；
- 房主权威；冷却默认 5 秒。

## 两种特效版本（F5 可切换）

| 版本 | 表现 | 未装 mod 的人 |
| --- | --- | --- |
| `Native` 原版素材 | 游戏气球技能的 `Balloon` 单位模型（爆点生成并 Burst）+ 烟雾弹烟雾 `100001` | 能看到（游戏原生） |
| `Unity` | 红色球体 + 橙红色爆炸粒子 | 看不到 |
| `Both` 两者都开 | 原版 FX 给所有人 + Unity 粒子给装 mod 的人 | 能看到原版部分 |

`Native` 版的原版素材通过网络 FX 通道广播，所以未装 mod 的客户端也会渲染；
`Unity` 版只走本 mod 的私有 FX id，只有装 mod 的客户端看得到。

## F5 设置

火遁设置已并入原来的 F5 面板：

- 火遁 CD
- 范围（米）
- 眩晕时长（秒）
- 飞行速度
- 特效版本（原版素材 / Unity 特效 / 两者都开）

数值滑条在非房主端禁用；特效版本按钮也只有房主能切。

## 爆炸音效

`fireball_explosion.wav` 截取自参考视频 0.72–1.85 秒（爆炸 + 语音），
房主与装 mod 的客户端在爆炸时播放；未装 mod 的客户端仍听游戏原版气球爆炸声。

```ini
[Fireball]
Key = R
Cooldown = 5
Speed = 24
StunDuration = 3
Radius = 4
EffectVersion = Both
```

## 已知占位

- `Native` 版的球体/气球 FX 是从 `cfg.Tables.TbFx` 的 AssetPath 里按
  `Bubble` / `Balloon` / `Gum` 关键字查找的；同时会按 `EUnitSubType.Balloon` 找气球单位，
  爆点生成并调用该单位的 `Burst`。日志会打印 `balloon=<id>`；`balloon=0` 表示没找到单位；
- 飞行的球体本身仍是 Unity 红色球体（原版素材只保证爆点可见）；
- 老师眩晕目前由房主调用 `TeacherStunComponent.ApplyStun`，跨客户端同步还要实测。
