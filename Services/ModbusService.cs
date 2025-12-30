using System.IO.Ports;
using ForceScope.Models;
using FluentModbus;

namespace ForceScope.Services
{
    /// <summary>
    /// Modbus RTU通信服务实现
    /// </summary>
    public class ModbusService : IModbusService, IDisposable
    {
        private SerialPort? _serialPort;
        private ModbusRtuClient? _modbusClient;
        private byte _slaveAddress;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public bool IsConnected => _serialPort?.IsOpen ?? false;

        public event EventHandler<ConnectionStatus>? ConnectionStatusChanged;

        public async Task<bool> ConnectAsync(SerialPortConfig config)
        {
            await _lock.WaitAsync();
            try
            {
                OnConnectionStatusChanged(ConnectionStatus.Connecting);

                if (_serialPort?.IsOpen == true)
                {
                    await DisconnectAsync();
                }

                _serialPort = new SerialPort
                {
                    PortName = config.PortName,
                    BaudRate = config.BaudRate,
                    DataBits = config.DataBits,
                    StopBits = config.StopBits,
                    Parity = config.Parity,
                    ReadTimeout = 1000,
                    WriteTimeout = 1000
                };

                _slaveAddress = config.SlaveAddress;

                _serialPort.Open();
                _modbusClient = new ModbusRtuClient();

                OnConnectionStatusChanged(ConnectionStatus.Connected);
                return true;
            }
            catch (Exception ex)
            {
                OnConnectionStatusChanged(ConnectionStatus.Error);
                System.Diagnostics.Debug.WriteLine($"连接失败: {ex.Message}");
                return false;
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task DisconnectAsync()
        {
            await _lock.WaitAsync();
            try
            {
                _modbusClient?.Dispose();
                _modbusClient = null;

                if (_serialPort?.IsOpen == true)
                {
                    _serialPort.Close();
                }
                _serialPort?.Dispose();
                _serialPort = null;

                OnConnectionStatusChanged(ConnectionStatus.Disconnected);
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort numberOfPoints)
        {
            await _lock.WaitAsync();
            try
            {
                if (_modbusClient == null || _serialPort == null)
                    throw new InvalidOperationException("未连接到设备");

                return await Task.Run(() =>
                {
                    var buffer = _modbusClient.ReadHoldingRegisters<ushort>(_slaveAddress, startAddress, numberOfPoints);
                    return buffer.ToArray();
                });
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort numberOfPoints)
        {
            await _lock.WaitAsync();
            try
            {
                if (_modbusClient == null || _serialPort == null)
                    throw new InvalidOperationException("未连接到设备");

                return await Task.Run(() =>
                {
                    var buffer = _modbusClient.ReadCoils(_slaveAddress, startAddress, numberOfPoints);
                    return buffer.ToArray().Select(b => b != 0).ToArray();
                });
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task WriteSingleRegisterAsync(ushort registerAddress, ushort value)
        {
            await _lock.WaitAsync();
            try
            {
                if (_modbusClient == null || _serialPort == null)
                    throw new InvalidOperationException("未连接到设备");

                await Task.Run(() => _modbusClient.WriteSingleRegister(_slaveAddress, registerAddress, value));
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task WriteSingleCoilAsync(ushort coilAddress, bool value)
        {
            await _lock.WaitAsync();
            try
            {
                if (_modbusClient == null || _serialPort == null)
                    throw new InvalidOperationException("未连接到设备");

                await Task.Run(() => _modbusClient.WriteSingleCoil(_slaveAddress, coilAddress, value));
            }
            finally
            {
                _lock.Release();
            }
        }

        private void OnConnectionStatusChanged(ConnectionStatus status)
        {
            ConnectionStatusChanged?.Invoke(this, status);
        }

        public void Dispose()
        {
            DisconnectAsync().Wait();
            _lock.Dispose();
        }
    }
}
