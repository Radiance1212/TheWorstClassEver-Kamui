# 火遁原型（0.1.3）

按 `R` 朝角色面朝方向发射一颗红色球体，碰到任意物体/角色后爆开：

- 爆点出现约 **0.5 秒**的灰色烟雾粒子；
- 对半径内（默认 4m）的老师施加 **3 秒**眩晕；
- 房主权威：只有房主能释放和判定伤害；装了 mod 的客户端会收到球体和烟雾的视觉同步；
- 冷却默认 5 秒。

当前是**机制验证版**：

- 火球用 Unity 红色球体占位，还没接泡泡糖的模型；
- 烟雾用粒子占位，还没接烟雾弹的原始烟雾；
- 眩晕调用 `TeacherStunComponent.ApplyStun`，如果老师客户端没同步，下一步再改走网络消息。

## 配置

`BepInEx\config\com.deepseek.perfectvanish.cfg`：

```ini
[Fireball]
Key = R
Cooldown = 5
Speed = 24
StunDuration = 3
Radius = 4
```

## 下一步

1. 从 `cfg.Tables.TbUnit` 找 `SubType == BubbleGum` 的模型，把 `bubbleTrans` 挂到火球上；
2. 用烟雾弹的 `SmokeComponent` / `SmokeEffectID` 替换粒子；
3. 确认老师眩晕是否跨客户端同步，必要时补一条网络消息。
