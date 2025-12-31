namespace ForceScope.Constants
{
    /// <summary>
    /// 应用程序常量定义
    /// 统一管理魔法数字，提升代码可维护性
    /// </summary>
    public static class AppConstants
    {
        /// <summary>
        /// Modbus通信相关常量
        /// </summary>
        public static class Modbus
        {
            /// <summary>
            /// 默认从机地址
            /// </summary>
            public const byte DefaultSlaveAddress = 1;

            /// <summary>
            /// 默认读取超时时间（毫秒）
            /// </summary>
            public const int DefaultReadTimeoutMs = 500;

            /// <summary>
            /// 默认写入超时时间（毫秒）
            /// </summary>
            public const int DefaultWriteTimeoutMs = 500;

            /// <summary>
            /// 读取请求之间的延迟（毫秒）
            /// </summary>
            public const int DefaultReadDelayMs = 5;

            /// <summary>
            /// 清零通道操作等待时间（毫秒）
            /// </summary>
            public const int ClearChannelWaitTimeMs = 50;

            /// <summary>
            /// 响应超时计数限制
            /// </summary>
            public const int ResponseTimeoutCount = 100;

            /// <summary>
            /// 线程休眠时间（毫秒）
            /// </summary>
            public const int ThreadSleepMs = 1;
        }

        /// <summary>
        /// 数据采集相关常量
        /// </summary>
        public static class DataAcquisition
        {
            /// <summary>
            /// 默认刷新间隔（毫秒）
            /// </summary>
            public const int DefaultRefreshIntervalMs = 100;

            /// <summary>
            /// 最小刷新间隔（毫秒）
            /// </summary>
            public const int MinRefreshIntervalMs = 10;

            /// <summary>
            /// 最大刷新间隔（毫秒）
            /// </summary>
            public const int MaxRefreshIntervalMs = 10000;

            /// <summary>
            /// 默认时间窗口（秒）
            /// </summary>
            public const double DefaultTimeWindowSeconds = 5.0;

            /// <summary>
            /// 防重入延迟（毫秒）
            /// </summary>
            public const int ReentrancePreventionDelayMs = 10;

            /// <summary>
            /// 错误重试等待时间（毫秒）
            /// </summary>
            public const int ErrorRetryWaitTimeMs = 100;
        }

        /// <summary>
        /// 传感器寄存器地址相关常量
        /// </summary>
        public static class SensorRegisters
        {
            /// <summary>
            /// 力值小数点配置地址
            /// </summary>
            public const ushort ForceDecimalAddress = 1568;

            /// <summary>
            /// 扭矩小数点配置地址
            /// </summary>
            public const ushort TorqueDecimalAddress = 1570;

            /// <summary>
            /// 力值数据起始地址
            /// </summary>
            public const ushort ForceDataStartAddress = 2560;

            /// <summary>
            /// 力值数据寄存器数量
            /// </summary>
            public const ushort ForceDataRegisterCount = 12;

            /// <summary>
            /// mV/V数据起始地址
            /// </summary>
            public const ushort MvVDataStartAddress = 2760;

            /// <summary>
            /// mV/V数据寄存器数量
            /// </summary>
            public const ushort MvVDataRegisterCount = 12;

            /// <summary>
            /// 小数点配置寄存器数量
            /// </summary>
            public const ushort DecimalConfigRegisterCount = 4;

            /// <summary>
            /// 传感器通道数量
            /// </summary>
            public const int ChannelCount = 6;

            /// <summary>
            /// 清零功能多功能码地址
            /// </summary>
            public const ushort ClearFunctionAddress = 1574;

            /// <summary>
            /// 清零通道1的功能码（通道1-6分别对应21-26）
            /// </summary>
            public const byte ClearChannelStartCode = 21;

            /// <summary>
            /// 清零所有通道的功能码
            /// </summary>
            public const byte ClearAllChannelsCode = 27;

            /// <summary>
            /// 解耦矩阵起始地址
            /// </summary>
            public const ushort DecouplingStartAddress = 1616;

            /// <summary>
            /// 解耦矩阵行数
            /// </summary>
            public const int DecouplingRowCount = 6;

            /// <summary>
            /// 每行元素数
            /// </summary>
            public const int ElementsPerRow = 6;

            /// <summary>
            /// 每个元素占用的寄存器数（32位整数占用2个16位寄存器）
            /// </summary>
            public const int RegistersPerElement = 2;

            /// <summary>
            /// 每行跳过的寄存器数（行间间隔）
            /// </summary>
            public const int SkipRegistersPerRow = 8;

            /// <summary>
            /// 保存参数地址
            /// </summary>
            public const ushort SaveParametersAddress = 1574;

            /// <summary>
            /// 保存参数功能码
            /// </summary>
            public const byte SaveParametersCode = 20;
        }

        /// <summary>
        /// 配置参数地址常量
        /// </summary>
        public static class ConfigRegisters
        {
            // 清零与跟踪设置
            public const ushort PowerOnClearSwitch = 1536;
            public const ushort PowerOnClearRange = 1538;
            public const ushort ZeroTrackingSwitch = 1540;
            public const ushort ZeroTrackingRange = 1542;

            // 滚波与稳定设置
            public const ushort StabilityCondition = 1544;
            public const ushort KalmanFilterLevel = 1546;
            public const ushort ArithmeticFilterLevel = 1548;
            public const ushort FirFilterLevel = 1550;

            // 系统信息
            public const ushort FirmwareVersion = 1554;

            // 采集设置
            public const ushort AcquisitionSpeed = 1562;
            public const ushort ForceUnit = 1564;
            public const ushort TorqueUnit = 1566;
            public const ushort ForceDecimalPlaces = 1568;
            public const ushort TorqueDecimalPlaces = 1570;

            // 温度补偿
            public const ushort TemperatureCompensationSwitch = 1572;

            // 通信协议设置
            public const ushort Rs485Protocol = 1588;
            public const ushort Rs485BaudRate = 1590;
            public const ushort ModbusDataFormat = 1592;
            public const ushort ModbusPacketInterval = 1594;
            public const ushort ModbusSlaveAddress = 1596;
            public const ushort ActiveUploadInterval = 1598;

            // 修正系数设置（CH1-CH6）
            public const ushort CorrectionK1 = 1628;
            public const ushort CorrectionK2 = 1648;
            public const ushort CorrectionK3 = 1668;
            public const ushort CorrectionK4 = 1688;
            public const ushort CorrectionK5 = 1708;
            public const ushort CorrectionK6 = 1728;
        }

        /// <summary>
        /// 默认配置值
        /// </summary>
        public static class DefaultConfig
        {
            /// <summary>
            /// 默认力值小数位数
            /// </summary>
            public const int ForceDecimalPlaces = 2;

            /// <summary>
            /// 默认扭矩小数位数
            /// </summary>
            public const int TorqueDecimalPlaces = 3;

            /// <summary>
            /// 力通道数量（Fx, Fy, Fz）
            /// </summary>
            public const int ForceChannelCount = 3;

            /// <summary>
            /// 扭矩通道数量（Mx, My, Mz）
            /// </summary>
            public const int TorqueChannelCount = 3;
        }

        /// <summary>
        /// 串口通信常用配置
        /// </summary>
        public static class SerialPortDefaults
        {
            /// <summary>
            /// 常用波特率列表
            /// </summary>
            public static readonly int[] BaudRates = { 2400, 4800, 9600, 19200, 38400, 57600, 115200 };

            /// <summary>
            /// 常用数据位列表
            /// </summary>
            public static readonly int[] DataBits = { 5, 6, 7, 8 };

            /// <summary>
            /// 默认波特率
            /// </summary>
            public const int DefaultBaudRate = 115200;

            /// <summary>
            /// 默认数据位
            /// </summary>
            public const int DefaultDataBits = 8;
        }
    }
}
