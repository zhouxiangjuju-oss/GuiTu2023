# 柜体绘图 GuiTu2023

![柜体绘图功能区](ribbon.png)

Windows x64 版 AutoCAD 2023 的独立二维板式家具制图扩展。命令前缀为 GTH，图层前缀为 GTH-。请勿将 Autodesk 程序集加入分发包。

## 构建

在源码目录的 PowerShell 中使用本机的 .NET Framework 4.x 编译器和 AutoCAD 2023 安装目录下的托管程序集。

~~~powershell
.\make.ps1 -Tests
~~~

如路径不同，可传入 -Acad 参数。make.ps1 不安装或启动 AutoCAD。库生成于 output\GuiTu2023.dll。测试程序直接引用生成的 DLL，在 STA 线程中构造 WPF 界面和 AdWindows 功能区对象，检查命令元数据、点击路由、设置读写、几何尺寸，并在 tests 生成截图和样图图元记录。运行测试产生的配置只写入 tests 目录。

需要重新制作样图和两个压缩包时，使用 Python 3 环境并安装 ezdxf 1.4.5 与 Pillow。它们只用于离线出图与打包，不进入插件安装包。

~~~powershell
python tests\specimen.py
python package.py
~~~

使用指南源文件 guide.html 的截图与命令占位符由 package.py 填充。打开 output\使用指南.html 阅读完整步骤。

## 代码入口

- code\Preferences.cs 负责数值校验和本地 XML 的替换式保存。
- code\Layout.cs 实现框架、饰板、面板均分、内抽和层板几何。
- code\Views.cs 负责板件轴向投影、普通直边匹配、指定剖切点和四视图排布。
- code\Actions.cs 负责应用入口、AutoCAD 编辑器提示、命令状态与取消。
- code\DrawingStore.cs 在一个数据库事务中创建图元、图层与文字样式，并读取二维结构。
- code\Tools.cs、Desk.cs、TopBar.cs、Workbench.cs 分别负责命令说明、WPF 面板与矢量图标、顶部功能区和宿主生命周期。
- PackageContents.xml 是可选的插件包清单，仅面向 Win64 和 R24.2。

## 宿主验证范围

tests\cadcheck.py 是额外的 AutoCAD 后台引擎检查程序，正常编译和打包不运行它。仅在允许从该位置加载 DLL 且使用初始配置的测试环境执行。它使用新建的临时图，检查部分命令及板件数量。若目录不在受信任位置，后台引擎可能直接拒绝 NETLOAD。保留安全策略。不要将宿主日志或本机脚本打包。

当前环境的后台引擎未能加载工作目录内的 DLL。AutoCAD 桌面端界面集成仍需实测。建议在新的毫米空白图中加载，确认 GTH、GTH4、GTHN、GTHTC、GTHSC 和撤销，然后切换工作空间，确认顶部选项卡仍可用。

## 素材范围

源码、界面图标、布局和示例采用本项目的实现。代码只引用本机开发接口，压缩包不分发 Autodesk 库、第三方插件、第三方源文件、字体或其他项目的图纸。示例图由本项目的几何结果生成。产品名称仅用于说明兼容性。
