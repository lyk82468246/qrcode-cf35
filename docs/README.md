# QRCode 文档索引

本目录保存 `qrcode-cf35` 面向使用者与维护者的长期稳定文档。动态变更与逐次提交记录保留在 Git 历史中，不写入稳定文档。

## 按任务查阅

| 我想做什么 | 阅读 |
| :--- | :--- |
| 了解项目定位、兼容矩阵与快速开始 | [README.md](../README.md) / [README.en.md](../README.en.md) |
| 理解双窗体生命周期、核心模块边界与编解码管线 | [ARCHITECTURE.md](ARCHITECTURE.md) |
| 使用 VS2008 编译、生成并校验 CAB 与绿色包 | [BUILDING.md](BUILDING.md) |
| 运行静态审计、宿主机回归测试与真机/模拟器验收 | [TESTING.md](TESTING.md) |
| 排查编译、`.vddproj`、Smart Minimize、OOM 或 RAPI 问题 | [TROUBLESHOOTING.md](TROUBLESHOOTING.md) |
| 核对 C# 3.0 / CF 3.5 与工程格式硬性红线 | [AGENTS.md](../AGENTS.md) |
| 查看第三方组件版本与开源协议 | [THIRD_PARTY.md](../THIRD_PARTY.md) |

## 维护纪律

1. 所有 Markdown 文档使用 **UTF-8（无 BOM）** 编码，内部链接统一使用相对路径。
2. 新事实直接改写对应主题段落，不在文末追加日期或提交流水账。
3. 修改源码或文档后，提交前必须通过静态合规审计：

```powershell
python scripts\audit_repo.py
```
