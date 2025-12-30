using ForceScope.Models;

namespace ForceScope.Services
{
    /// <summary>
    /// Modbus通信服务接口
    /// </summary>
    public interface IModbusService
    {
        bool IsConnected { get; }
        event EventHandler<ConnectionStatus>? ConnectionStatusChanged;
        
        Task<bool> ConnectAsync(SerialPortConfig config);
        Task DisconnectAsync();
        Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort numberOfPoints);
        Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort numberOfPoints);
        Task WriteSingleRegisterAsync(ushort registerAddress, ushort value);
        Task WriteSingleCoilAsync(ushort coilAddress, bool value);
    }
}
