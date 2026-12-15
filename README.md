# Aime Manager 1.1

Windows 本地账号管理器，支持新建、编辑、删除、切换和 JSON 导入导出。Aime 号按 20 位数字字符串保存，保留前导零。程序无需联网，不启动游戏。

![模拟账号界面](preview.png)

## 使用

下载 [AimeManager-v1.1.zip](./AimeManager-v1.1.zip)，解压到游戏根目录下的 AimeManager 文件夹。请确认以下两个文件位于同一游戏目录下。

    AimeManager/AimeManager.exe
    HDD/bin/DEVICE/aime.txt

运行环境为 Windows 和 .NET Framework 4.8 或兼容更新版。启动后手动新建账号，点击“切换”写入号码。建议在游戏关闭时切换。首次切换前会在程序旁保存原号备份。账号文件和备份均为明文，请妥善保管。

## 从源码构建

在 Windows PowerShell 中运行以下命令，编译程序、运行临时目录测试并生成分发包。

    .\build.ps1 -Test

源码版程序在 app 下，默认向上两级寻找 HDD。分发版向上一级寻找 HDD。两者均以程序目录为基准。详细说明见 [使用说明](app/使用说明.txt)。
"# AimeManager" 
