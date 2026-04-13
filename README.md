# ExplorerMax

基于 UWP 平台的 Windows 10/11 功能增强型文件管理器，使用 C# 和 XAML 构建。

## 功能特性

- **文件浏览** — 支持面包屑路径栏，快速导航完整文件系统
- **文件操作** — 复制、移动、重命名、删除，附带实时进度显示
- **文件预览** — 支持图片、Office 文档（Excel、PPT）等格式预览
- **哈希计算** — 计算文件哈希值（MD5、SHA 等）
- **WiFi 分享** — 内置 HTTP 服务器，局域网内通过二维码分享文件
- **文件加密** — 对文件加锁保护，需密码解锁
- **快速搜索** — 基于索引的高速文件搜索
- **压缩包支持** — 浏览与解压 ZIP 等压缩文件
- **多语言** — 支持中文（简体）、英文、日文、阿拉伯文、西班牙文

## 环境要求

- Windows 10 1803（版本号 17134）及以上
- Visual Studio 2017+ 并安装 UWP 开发工作负载
- Windows 10 SDK 17763

## 构建步骤

1. 用 Visual Studio 打开 `ExplorerMax.sln`
2. 还原 NuGet 包
3. 编译并部署到设备或模拟器

## 技术栈

- UWP（通用 Windows 平台）
- C# / XAML
- [Windows Community Toolkit](https://github.com/CommunityToolkit/WindowsCommunityToolkit)
- [Restup](https://github.com/tkoopman/restup) — 嵌入式 HTTP 服务器
- DocumentFormat.OpenXml — Office 文档支持
- QRCoder — 二维码生成

## 许可证

MIT
