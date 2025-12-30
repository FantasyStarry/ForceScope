# ForceScope

一个基于 WPF 的 ForceScope 应用程序，用于与嵌入式设备通过 Modbus 协议进行通信。

## 项目结构

- **Commands**: 包含命令实现
- **Converters**: 包含值转换器
- **Models**: 包含数据模型
- **Services**: 包含服务实现（如 Modbus 服务）
- **Styles**: 包含 XAML 样式
- **ViewModels**: 包含视图模型

## 功能

- 串口通信
- Modbus 协议支持
- 实时数据监控

## 依赖

- .NET 8.0
- WPF (Windows Presentation Foundation)

## 构建

1. 确保已安装 .NET 8.0 SDK
2. 运行 `dotnet build` 进行构建