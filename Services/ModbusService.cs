using System.IO.Ports;
using ForceScope.Models;

namespace ForceScope.Services
{
    /// <summary>
    /// Modbus RTU通信服务实现（原生System.IO.Ports）
    /// </summary>
    public class ModbusService : IModbusService, IDisposable
    {
        private SerialPort? _serialPort;
        private byte _slaveAddress;
        private readonly object _lock = new();
        private volatile bool _isDisconnecting = false;

        public bool IsConnected => _serialPort?.IsOpen ?? false;

        public event EventHandler<ConnectionStatus>? ConnectionStatusChanged;

        public async Task<bool> ConnectAsync(SerialPortConfig config)
        {
            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    try
                    {
                        OnConnectionStatusChanged(ConnectionStatus.Connecting);
                        _isDisconnecting = false;

                        // 如果已连接，先关闭
                        if (_serialPort?.IsOpen == true)
                        {
                            try
                            {
                                _serialPort.Close();
                                _serialPort.Dispose();
                            }
                            catch { }
                            _serialPort = null;
                        }

                        _serialPort = new SerialPort
                        {
                            PortName = config.PortName,
                            BaudRate = config.BaudRate,
                            DataBits = config.DataBits,
                            StopBits = config.StopBits,
                            Parity = config.Parity,
                            ReadTimeout = 500,
                            WriteTimeout = 500
                        };

                        _slaveAddress = config.SlaveAddress;
                        _serialPort.Open();

                        OnConnectionStatusChanged(ConnectionStatus.Connected);
                        return true;
                    }
                    catch (Exception ex)
                    {
                        OnConnectionStatusChanged(ConnectionStatus.Error);
                        System.Diagnostics.Debug.WriteLine($"连接失败: {ex.Message}");
                        return false;
                    }
                }
            });
        }

        public async Task DisconnectAsync()
        {
            _isDisconnecting = true;
            
            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort != null)
                    {
                        try
                        {
                            if (_serialPort.IsOpen)
                            {
                                _serialPort.DiscardInBuffer();
                                _serialPort.DiscardOutBuffer();
                                _serialPort.Close();
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"关闭串口时出错: {ex.Message}");
                        }
                        finally
                        {
                            try { _serialPort.Dispose(); } catch { }
                            _serialPort = null;
                        }
                    }

                    OnConnectionStatusChanged(ConnectionStatus.Disconnected);
                }
            });
        }

        public async Task<ushort[]> ReadHoldingRegistersAsync(ushort startAddress, ushort numberOfPoints)
        {
            // 如果正在断开连接，直接返回
            if (_isDisconnecting)
                throw new InvalidOperationException("未连接到设备");

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new InvalidOperationException("未连接到设备");

                    // 构建Modbus RTU读保持寄存器请求 (功能码 0x03)
                    byte[] request = new byte[8];
                    request[0] = _slaveAddress;
                    request[1] = 0x03;
                    request[2] = (byte)(startAddress >> 8);
                    request[3] = (byte)(startAddress & 0xFF);
                    request[4] = (byte)(numberOfPoints >> 8);
                    request[5] = (byte)(numberOfPoints & 0xFF);

                    ushort crc = CalculateCrc16(request, 0, 6);
                    request[6] = (byte)(crc & 0xFF);
                    request[7] = (byte)(crc >> 8);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(5);

                    int expectedLength = 3 + numberOfPoints * 2 + 2;
                    byte[] response = new byte[expectedLength];
                    int bytesRead = 0;
                    int timeout = 0;
                    
                    while (bytesRead < expectedLength && timeout < 100)
                    {
                        if (_serialPort.BytesToRead > 0)
                        {
                            bytesRead += _serialPort.Read(response, bytesRead, expectedLength - bytesRead);
                        }
                        else
                        {
                            Thread.Sleep(1);
                            timeout += 1;
                        }
                    }

                    if (bytesRead < expectedLength)
                        throw new InvalidOperationException($"响应数据不完整: 期望{expectedLength}字节, 实际{bytesRead}字节");

                    if (response[0] != _slaveAddress)
                        throw new InvalidOperationException($"从机地址不匹配");

                    if (response[1] != 0x03)
                        throw new InvalidOperationException($"功能码错误: {response[1]}");

                    ushort receivedCrc = (ushort)((response[bytesRead - 1] << 8) | response[bytesRead - 2]);
                    ushort calculatedCrc = CalculateCrc16(response, 0, bytesRead - 2);
                    if (receivedCrc != calculatedCrc)
                        throw new InvalidOperationException($"CRC校验失败");

                    ushort[] result = new ushort[numberOfPoints];
                    for (int i = 0; i < numberOfPoints; i++)
                    {
                        result[i] = (ushort)((response[3 + i * 2] << 8) | response[3 + i * 2 + 1]);
                    }

                    return result;
                }
            });
        }

        public async Task<bool[]> ReadCoilsAsync(ushort startAddress, ushort numberOfPoints)
        {
            if (_isDisconnecting)
                throw new InvalidOperationException("未连接到设备");

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new InvalidOperationException("未连接到设备");

                    byte[] request = new byte[8];
                    request[0] = _slaveAddress;
                    request[1] = 0x01;
                    request[2] = (byte)(startAddress >> 8);
                    request[3] = (byte)(startAddress & 0xFF);
                    request[4] = (byte)(numberOfPoints >> 8);
                    request[5] = (byte)(numberOfPoints & 0xFF);

                    ushort crc = CalculateCrc16(request, 0, 6);
                    request[6] = (byte)(crc & 0xFF);
                    request[7] = (byte)(crc >> 8);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    int byteCount = (numberOfPoints + 7) / 8;
                    int expectedLength = 3 + byteCount + 2;
                    byte[] response = new byte[expectedLength];
                    int bytesRead = 0;
                    int timeout = 0;
                    
                    while (bytesRead < expectedLength && timeout < 50)
                    {
                        if (_serialPort.BytesToRead > 0)
                        {
                            bytesRead += _serialPort.Read(response, bytesRead, expectedLength - bytesRead);
                        }
                        else
                        {
                            Thread.Sleep(5);
                            timeout += 5;
                        }
                    }

                    if (bytesRead < expectedLength)
                        throw new InvalidOperationException($"响应数据不完整");

                    bool[] result = new bool[numberOfPoints];
                    for (int i = 0; i < numberOfPoints; i++)
                    {
                        int byteIndex = i / 8;
                        int bitIndex = i % 8;
                        result[i] = ((response[3 + byteIndex] >> bitIndex) & 0x01) == 1;
                    }

                    return result;
                }
            });
        }

        public async Task WriteSingleRegisterAsync(ushort registerAddress, ushort value)
        {
            if (_isDisconnecting)
                throw new InvalidOperationException("未连接到设备");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new InvalidOperationException("未连接到设备");

                    byte[] request = new byte[8];
                    request[0] = _slaveAddress;
                    request[1] = 0x06;
                    request[2] = (byte)(registerAddress >> 8);
                    request[3] = (byte)(registerAddress & 0xFF);
                    request[4] = (byte)(value >> 8);
                    request[5] = (byte)(value & 0xFF);

                    ushort crc = CalculateCrc16(request, 0, 6);
                    request[6] = (byte)(crc & 0xFF);
                    request[7] = (byte)(crc >> 8);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    byte[] response = new byte[8];
                    _serialPort.Read(response, 0, 8);
                }
            });
        }

        public async Task WriteSingleCoilAsync(ushort coilAddress, bool value)
        {
            if (_isDisconnecting)
                throw new InvalidOperationException("未连接到设备");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new InvalidOperationException("未连接到设备");

                    byte[] request = new byte[8];
                    request[0] = _slaveAddress;
                    request[1] = 0x05;
                    request[2] = (byte)(coilAddress >> 8);
                    request[3] = (byte)(coilAddress & 0xFF);
                    request[4] = value ? (byte)0xFF : (byte)0x00;
                    request[5] = 0x00;

                    ushort crc = CalculateCrc16(request, 0, 6);
                    request[6] = (byte)(crc & 0xFF);
                    request[7] = (byte)(crc >> 8);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    byte[] response = new byte[8];
                    _serialPort.Read(response, 0, 8);
                }
            });
        }

        /// <summary>
        /// 计算Modbus CRC16校验码
        /// </summary>
        private ushort CalculateCrc16(byte[] data, int offset, int length)
        {
            ushort crc = 0xFFFF;
            for (int i = offset; i < offset + length; i++)
            {
                crc ^= data[i];
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc >>= 1;
                        crc ^= 0xA001;
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }
            return crc;
        }

        private void OnConnectionStatusChanged(ConnectionStatus status)
        {
            ConnectionStatusChanged?.Invoke(this, status);
        }

        public void Dispose()
        {
            _isDisconnecting = true;
            lock (_lock)
            {
                if (_serialPort != null)
                {
                    try { _serialPort.Close(); } catch { }
                    try { _serialPort.Dispose(); } catch { }
                    _serialPort = null;
                }
            }
        }
    }
}