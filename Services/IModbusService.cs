using ForceScope.Models;

namespace ForceScope.Services
{
    /// <summary>
    /// Modbus通信服务接口
    /// </summary>
    public interface IModbusService : IDisposable
    {
        /// <summary>
        /// 是否已连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 从机地址
        /// </summary>
        byte SlaveAddress { get; set; }

        /// <summary>
        /// 连接状态改变事件
        /// </summary>
        event EventHandler<ConnectionStatus>? ConnectionStatusChanged;
        
        /// <summary>
        /// 连接设备
        /// </summary>
        Task<bool> ConnectAsync(SerialPortConfig config);

        /// <summary>
        /// 断开连接
        /// </summary>
        Task DisconnectAsync();

        /// <summary>
        /// 读取保持寄存器
        /// </summary>
        Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort numberOfPoints);

        /// <summary>
        /// 读取线圈
        /// </summary>
        Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort numberOfPoints);

        /// <summary>
        /// 写单个寄存器
        /// </summary>
        Task WriteSingleRegisterAsync(ushort registerAddress, ushort value);

        /// <summary>
        /// 写单个线圈
        /// </summary>
        Task WriteSingleCoilAsync(ushort coilAddress, bool value);

        /// <summary>
        /// 写多个寄存器
        /// </summary>
        Task WriteMultipleRegistersAsync(ushort startAddress, ushort[] values);

        /// <summary>
        /// 暂停后台读取（用于执行写操作时避免冲突）
        /// </summary>
        void PauseReading();

        /// <summary>
        /// 恢复后台读取
        /// </summary>
        void ResumeReading();

        /// <summary>
        /// 清零指定通道或所有通道
        /// </summary>
        /// <param name="channel">通道号（1-6表示单个通道，7表示所有通道）</param>
        Task ClearChannelAsync(int channel);

        /// <summary>
        /// 读取解耦系数矩阵
        /// </summary>
        /// <returns>6x6的解耦系数矩阵</returns>
        Task<int[,]> ReadDecouplingMatrixAsync();

        /// <summary>
        /// 写入解耦系数矩阵
        /// </summary>
        /// <param name="matrix">6x6的解耦系数矩阵</param>
        Task WriteDecouplingMatrixAsync(int[,] matrix);

        /// <summary>
        /// 读取配置参数
        /// </summary>
        /// <param name="address">配置参数地址</param>
        Task<int> ReadConfigParameterAsync(ushort address);

        /// <summary>
        /// 写入配置参数
        /// </summary>
        /// <param name="address">配置参数地址</param>
        /// <param name="value">参数值（32位整数）</param>
        Task WriteConfigParameterAsync(ushort address, int value);

        /// <summary>
        /// 保存配置参数到设备
        /// </summary>
        Task SaveConfigParametersAsync();
    }
}
