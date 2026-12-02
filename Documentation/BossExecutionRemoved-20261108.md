# 处决已移除（2026-11-08）

按用户最新要求，移除整套 Boss 处决功能。普通攻击致命后立即沿用原来的死亡表现、掉落、OnDeath 和关卡推进，不再等待 E。保留剧情 Boss 原有结局。

- 撤掉 Health/NailongHealth 的延迟死亡分支；撤掉玩家处决安装、控制锁、镜头偏转、无敌和投棒输入拦截；移除步枪处决专用覆盖，保留普通瞄准/移动/射击代码。
- 通过 Unity 原生 API 移除四个 Boss Prefab 上的处决组件和六个 Controller 中共 42 个专用状态。普通攻击/死亡状态和动画不回滚，其他已有改动保留。
- 四份运行脚本、九份配对配置、十八份动画及 meta 已备份到 `LOCAL_OUTPUT/execution-removal-20261108/archive/`，之后从 Assets 移除。删除前原生依赖扫描剩余引用为零；运行时代码无动态加载入口。历史文档、Tools、截图、失败记录及备份保留；旧处决构建/验证工具已退役，不能用于当前项目，也不要执行旧迁移来重新启用功能。
- 没有停止用户正在进行的 Play。移除前保存运行快照及存档备份。Unity 重编译重置了静态进度/背包字典，已补回原先一条击败记录、一份双刀，并补回已消失 Boss 的进度身份注册。未传送、未补血、未给新奖励、未重开场景。

验证：重新编译完成，无编译错误；27 项检查通过（运行脚本类型不再存在、资源入口撤除、Prefab 无 missing script、Controller 保留普通动作、两套生命组件零血立即死亡且仅通知一次）。测试在临时场景创建无奖励的生命组件，未击杀用户场景 Boss。

最终原运行位置 `(222.31,42.45,445.32)`、58HP、木棒、原双刀背包、检查点及 Cappuccino 已击败进度均核对；五个原场景仍不 dirty，Play 保持运行。正式存档和 .bak 哈希未变。证据：`LOCAL_OUTPUT/execution-removal-20261108/` 下 removed.json、verification.json、session-restored.json、encounter-registry-restored.json、final-saves.json。

未执行独立构建或完整通关；这次验收限定为撤除处决与恢复直接死亡路径。
