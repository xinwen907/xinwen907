# Expedia Shot · 截图查价助手

Windows 本地程序：拖入机票截图，或粘贴剪贴板中的截图，自动通过本机 Codex 识别行程并调用已启用的 Expedia 插件查询报价。

不需要单独填写 OpenAI 或 Expedia API Key。程序使用本机 Codex 的正常登录与插件调用方式，不读取认证文件、密码或浏览器 Cookie。

## 使用前准备

- Windows，已安装 .NET Framework 4.8。
- 本机已安装 Codex，命令行能够运行 `codex`。
- Codex 已通过 ChatGPT 账号登录，且 Expedia 插件已安装、启用并可正常查询。
- 查询时电脑需要联网；查询会使用你的 Codex 账号额度，并受账号、插件和网络可用性影响。

如果尚未登录，在终端运行 `codex login` 并按官方登录流程操作。可以在 Codex 的插件界面确认 Expedia 的连接状态。不要把密码、密钥或登录文件填进本程序或提交到 GitHub。

## 开始查价

1. 将发布包解压到一个文件夹，保留 `ExpediaShot.exe` 和 `result.schema.json` 在同一目录。
2. 双击 `ExpediaShot.exe`。
3. 将机票截图拖入窗口，或者复制截图后在程序中粘贴。程序会自动开始查询。
4. 查看识别出的机场、日期、航班、人数、舱等，以及 Expedia 返回的币种和含税报价。
5. 检查程序显示的年份、币种等假设，以及缺失条件和匹配差异。必要时补充更完整的截图后重新查询。

取消、失败、插件不可用或没有匹配结果时，程序应显示对应状态，不生成价格，也不把旧报价当作本次成功结果。

## 如何理解结果

程序提供的是 **Expedia 查询阶段返回的报价**，不是已锁定的最终支付价。票价和余位可能变化，进入预订流程后仍需核对最终金额及费用；程序不会自动购票或付款。

航班、时间和商务舱名称一致，也不代表行李、退改、票价等级、会员权益等条件完全一致。截图或查询结果没有提供的信息会保留为未知，不能据此宣称完全同款。

截图只显示 `$` 时不能直接认定是美元；缺少年份时需要显示采用的年份假设。只有币种和价格口径均一致时，差价才具有可比性。

## 数据与运行记录

- 截图会交给你已登录的 Codex 处理；识别出的行程查询条件会发送给 Expedia 插件。
- 本地运行目录为 `%LOCALAPPDATA%\ExpediaShot\runs`。
- 程序保留净化后的结果，不持久保存原始 CLI 事件流。
- 查询用的图片副本会在结束时删除；粘贴产生的临时图片在关闭程序时删除。你的原图不变。
- 源码仓库不应包含截图、个人行程记录、运行日志、账号认证文件或密钥；这些内容已在 `.gitignore` 中排除。

仅提交 `.gitignore` 并不会清除已经被 Git 跟踪的文件。上传代码前仍应检查提交内容。

## 从源码构建

项目结构：

```text
expedia-shot/
  src/                    C# 程序源码
  result.schema.json      Codex 结构化结果约束
  build.ps1               Windows 构建脚本
  dist/                   构建输出，不提交 Git
```

在项目目录打开 PowerShell，运行：

```powershell
.\build.ps1
```

脚本使用 Windows Framework64 的 C# 编译器编译 `src/*.cs`，生成 `dist/ExpediaShot.exe`，并复制 `result.schema.json` 至 `dist/`。脚本不下载依赖，不修改系统配置，也不递归删除目录。

## 当前边界

当前版本支持一张截图中的单程或往返机票，每个方向一段直飞；多城市、转机和酒店暂不支持。缺失关键条件时会提示补充，不能保证任意截图都能正确识别。

这是依赖本机 Codex 和已连接 Expedia 插件的个人 Windows 工具。它不能脱离 Codex 独立运行，也不是可部署到普通服务器的 Expedia API 服务。更换电脑或账号后，需要重新确认 Codex 登录、插件连接及查询权限。

参考：[Codex 非交互模式](https://learn.chatgpt.com/docs/non-interactive-mode)、[Codex 插件](https://learn.chatgpt.com/docs/plugins)。
