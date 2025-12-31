using System.IO.Ports;
using ForceScope.Models;
using ForceScope.Constants;
using ForceScope.Exceptions;

namespace ForceScope.Services
{
    /// <summary>
    /// Modbus RTU通信服务实现（原生System.IO.Ports）
    /// 参考 SixForce 项目的设计模式，添加读写暂停机制
    /// </summary>
    public class ModbusService : IModbusService
    {
        private SerialPort? _serialPort;
        private byte _slaveAddress;
        private readonly object _lock = new();
        private volatile bool _isDisconnecting = false;
        private volatile bool _isReadingPaused = false;

        public bool IsConnected => _serialPort?.IsOpen ?? false;

        public byte SlaveAddress
        {
            get => _slaveAddress;
            set => _slaveAddress = value;
        }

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
                            ReadTimeout = AppConstants.Modbus.DefaultReadTimeoutMs,
                            WriteTimeout = AppConstants.Modbus.DefaultWriteTimeoutMs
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
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting || _isReadingPaused)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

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

                    int expectedLength = 3 + numberOfPoints * 2 + 2;
                    byte[] response = new byte[expectedLength];
                    int bytesRead = 0;
                    
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    while (bytesRead < expectedLength && sw.ElapsedMilliseconds < _serialPort.ReadTimeout)
                    {
                        int available = _serialPort.BytesToRead;
                        if (available > 0)
                        {
                            int toRead = Math.Min(available, expectedLength - bytesRead);
                            bytesRead += _serialPort.Read(response, bytesRead, toRead);
                        }
                        else if (bytesRead == 0)
                        {
                            Thread.SpinWait(100);
                        }
                    }

                    if (bytesRead < expectedLength)
                        throw new ModbusException(ModbusErrorType.IncompleteResponse, 
                            $"响应数据不完整: 期望{expectedLength}字节, 实际{bytesRead}字节");

                    if (response[0] != _slaveAddress)
                        throw new ModbusException(ModbusErrorType.SlaveAddressMismatch, 
                            $"从机地址不匹配", _slaveAddress, startAddress);

                    if (response[1] != 0x03)
                        throw new ModbusException(ModbusErrorType.FunctionCodeError, 
                            $"功能码错误: {response[1]}", _slaveAddress, startAddress);

                    ushort receivedCrc = (ushort)((response[bytesRead - 1] << 8) | response[bytesRead - 2]);
                    ushort calculatedCrc = CalculateCrc16(response, 0, bytesRead - 2);
                    if (receivedCrc != calculatedCrc)
                        throw new CrcValidationException(calculatedCrc, receivedCrc, _slaveAddress, startAddress);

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
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting || _isReadingPaused)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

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
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting || _isReadingPaused)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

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
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting || _isReadingPaused)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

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

        /// <summary>
        /// 写多个寄存器（功能码 0x10）
        /// </summary>
        public async Task WriteMultipleRegistersAsync(ushort startAddress, ushort[] values)
        {
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting || _isReadingPaused)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

                    ushort count = (ushort)values.Length;
                    byte byteCount = (byte)(count * 2);
                    byte[] request = new byte[7 + byteCount + 2];

                    request[0] = _slaveAddress;
                    request[1] = 0x10; // 写多个寄存器
                    request[2] = (byte)(startAddress >> 8);
                    request[3] = (byte)(startAddress & 0xFF);
                    request[4] = (byte)(count >> 8);
                    request[5] = (byte)(count & 0xFF);
                    request[6] = byteCount;

                    for (int i = 0; i < count; i++)
                    {
                        request[7 + i * 2] = (byte)(values[i] >> 8);
                        request[8 + i * 2] = (byte)(values[i] & 0xFF);
                    }

                    ushort crc = CalculateCrc16(request, 0, 7 + byteCount);
                    request[7 + byteCount] = (byte)(crc & 0xFF);
                    request[8 + byteCount] = (byte)(crc >> 8);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    // 读取响应
                    byte[] response = new byte[8];
                    int bytesRead = _serialPort.Read(response, 0, 8);

                    if (bytesRead < 8)
                        throw new ModbusException(ModbusErrorType.IncompleteResponse, "响应数据不完整");
                }
            });
        }

        /// <summary>
        /// 暂停后台读取（用于执行写操作时避免冲突）
        /// </summary>
        public void PauseReading()
        {
            _isReadingPaused = true;
        }

        /// <summary>
        /// 恢复后台读取
        /// </summary>
        public void ResumeReading()
        {
            _isReadingPaused = false;
        }

        /// <summary>
        /// 清零指定通道或所有通道
        /// </summary>
        /// <param name="channel">通道号（1-6表示单个通道，7表示所有通道）</param>
        public async Task ClearChannelAsync(int channel)
        {
            if (channel < 1 || channel > 7)
                throw new ArgumentException("通道号必须是1-7");

            // 暂停后台读取
            PauseReading();
            // 等待一小段时间，确保当前正在进行的读取操作完成
            await Task.Delay(AppConstants.Modbus.ClearChannelWaitTimeMs);

            try
            {
                await Task.Run(() =>
                {
                    lock (_lock)
                    {
                        if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                            throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                        ushort address = AppConstants.SensorRegisters.ClearFunctionAddress;
                        ushort count = 2;
                        byte functionCode;

                        if (channel >= 1 && channel <= 6)
                            functionCode = (byte)(AppConstants.SensorRegisters.ClearChannelStartCode + (channel - 1));
                        else // channel == 7
                            functionCode = AppConstants.SensorRegisters.ClearAllChannelsCode;

                        byte[] request = new byte[13];
                        request[0] = _slaveAddress;
                        request[1] = 0x10; // 写多个寄存器
                        request[2] = (byte)(address >> 8);
                        request[3] = (byte)(address & 0xFF);
                        request[4] = (byte)(count >> 8);
                        request[5] = (byte)(count & 0xFF);
                        request[6] = 0x04; // 字节数（写2个寄存器=4字节）
                        request[7] = 0x00;
                        request[8] = 0x00;
                        request[9] = 0x00;
                        request[10] = functionCode; // 功能码

                        ushort crc = CalculateCrc16(request, 0, 11);
                        request[11] = (byte)(crc & 0xFF);
                        request[12] = (byte)(crc >> 8);

                        _serialPort.DiscardInBuffer();
                        _serialPort.DiscardOutBuffer();
                        _serialPort.Write(request, 0, request.Length);

                        Thread.Sleep(20);

                        // 读取响应
                        byte[] response = new byte[8];
                        _serialPort.Read(response, 0, 8);
                    }
                });
            }
            finally
            {
                // 无论成功还是失败，都要恢复后台读取
                ResumeReading();
            }
        }

        /// <summary>
        /// 读取解耦系数矩阵
        /// </summary>
        public async Task<int[,]> ReadDecouplingMatrixAsync()
        {
            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            int[,] matrix = new int[AppConstants.SensorRegisters.DecouplingRowCount, 
                                     AppConstants.SensorRegisters.ElementsPerRow];

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                    for (int row = 0; row < matrix.GetLength(0); row++)
                    {
                        for (int col = 0; col < matrix.GetLength(1); col++)
                        {
                            // 计算当前元素的寄存器地址
                            ushort address = (ushort)(AppConstants.SensorRegisters.DecouplingStartAddress +
                                row * (AppConstants.SensorRegisters.ElementsPerRow * AppConstants.SensorRegisters.RegistersPerElement + 
                                       AppConstants.SensorRegisters.SkipRegistersPerRow) +
                                col * AppConstants.SensorRegisters.RegistersPerElement);

                            // 读取2个寄存器（32位整数）
                            byte[] request = BuildReadRequest(_slaveAddress, address, 2);
                            _serialPort.DiscardInBuffer();
                            _serialPort.DiscardOutBuffer();
                            _serialPort.Write(request, 0, request.Length);

                            Thread.Sleep(20);

                            // 读取响应（3字节头 + 4字节数据 + 2字节CRC）
                            int expectedLength = 9;
                            byte[] response = new byte[expectedLength];
                            int bytesRead = _serialPort.Read(response, 0, expectedLength);

                            if (bytesRead < expectedLength)
                                throw new ModbusException(ModbusErrorType.IncompleteResponse, 
                                    $"响应数据不完整: 期望{expectedLength}字节, 实际{bytesRead}字节");

                            if (response[0] != _slaveAddress)
                                throw new ModbusException(ModbusErrorType.SlaveAddressMismatch, 
                                    $"从机地址不匹配", _slaveAddress, address);

                            if (response[1] != 0x03)
                                throw new ModbusException(ModbusErrorType.InvalidFunctionCode, 
                                    $"功能码错误", _slaveAddress, address);

                            // 解析两个寄存器为32位整数（高字在前）
                            int value = (response[3] << 24) | (response[4] << 16) |
                                       (response[5] << 8) | response[6];
                            matrix[row, col] = value;

                            // 给设备一些缓冲时间
                            Thread.Sleep(5);
                        }
                    }

                    return matrix;
                }
            });
        }

        /// <summary>
        /// 写入解耦系数矩阵
        /// </summary>
        public async Task WriteDecouplingMatrixAsync(int[,] matrix)
        {
            if (matrix.GetLength(0) != 6 || matrix.GetLength(1) != 6)
                throw new ArgumentException("矩阵必须是6x6");

            if (_isDisconnecting || _isReadingPaused)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备或读取被暂停");

            // 暂停后台读取
            PauseReading();
            await Task.Delay(AppConstants.Modbus.ClearChannelWaitTimeMs);

            try
            {
                await Task.Run(() =>
                {
                    lock (_lock)
                    {
                        if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                            throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                        for (int row = 0; row < matrix.GetLength(0); row++)
                        {
                            for (int col = 0; col < matrix.GetLength(1); col++)
                            {
                                // 计算当前元素的寄存器地址
                                ushort address = (ushort)(AppConstants.SensorRegisters.DecouplingStartAddress +
                                    row * (AppConstants.SensorRegisters.ElementsPerRow * AppConstants.SensorRegisters.RegistersPerElement + 
                                           AppConstants.SensorRegisters.SkipRegistersPerRow) +
                                    col * AppConstants.SensorRegisters.RegistersPerElement);

                                int value = matrix[row, col];

                                // 构建写2个寄存器的写入请求（32位整数）
                                byte[] request = BuildWriteTwoRegistersRequest(_slaveAddress, address, value);
                                
                                _serialPort.DiscardInBuffer();
                                _serialPort.DiscardOutBuffer();
                                _serialPort.Write(request, 0, request.Length);

                                Thread.Sleep(20);

                                // 读取响应
                                byte[] response = new byte[8];
                                int bytesRead = _serialPort.Read(response, 0, 8);

                                if (bytesRead < 8 || response[1] != 0x10)
                                    throw new ModbusException(ModbusErrorType.WriteError, 
                                        $"写入失败: [{row},{col}]", _slaveAddress, address);

                                // 给设备一些缓冲时间
                                Thread.Sleep(10);
                            }
                        }

                        // 写入完成后，保存参数
                        SaveParametersToDevice();
                    }
                });
            }
            finally
            {
                // 恢复后台读取
                ResumeReading();
            }
        }

        /// <summary>
        /// 保存参数到设备
        /// </summary>
        private void SaveParametersToDevice()
        {
            ushort address = AppConstants.SensorRegisters.SaveParametersAddress;
            ushort count = 2;
            byte functionCode = AppConstants.SensorRegisters.SaveParametersCode;

            byte[] request = new byte[13];
            request[0] = _slaveAddress;
            request[1] = 0x10; // 写多个寄存器
            request[2] = (byte)(address >> 8);
            request[3] = (byte)(address & 0xFF);
            request[4] = (byte)(count >> 8);
            request[5] = (byte)(count & 0xFF);
            request[6] = 0x04; // 字节数
            request[7] = 0x00;
            request[8] = 0x00;
            request[9] = 0x00;
            request[10] = functionCode;

            ushort crc = CalculateCrc16(request, 0, 11);
            request[11] = (byte)(crc & 0xFF);
            request[12] = (byte)(crc >> 8);

            _serialPort.DiscardInBuffer();
            _serialPort.DiscardOutBuffer();
            _serialPort.Write(request, 0, request.Length);

            Thread.Sleep(100); // 给设备更多时间保存参数

            byte[] response = new byte[8];
            _serialPort.Read(response, 0, 8);
        }

        /// <summary>
        /// 构建读取请求
        /// </summary>
        private byte[] BuildReadRequest(byte slaveAddress, ushort startAddress, ushort count)
        {
            byte[] request = new byte[8];
            request[0] = slaveAddress;
            request[1] = 0x03; // 读保持寄存器
            request[2] = (byte)(startAddress >> 8);
            request[3] = (byte)(startAddress & 0xFF);
            request[4] = (byte)(count >> 8);
            request[5] = (byte)(count & 0xFF);

            ushort crc = CalculateCrc16(request, 0, 6);
            request[6] = (byte)(crc & 0xFF);
            request[7] = (byte)(crc >> 8);

            return request;
        }

        /// <summary>
        /// 构建写2个寄存器（32位整数）的写入请求
        /// </summary>
        private byte[] BuildWriteTwoRegistersRequest(byte slaveAddress, ushort startAddress, int value)
        {
            byte[] request = new byte[13];
            request[0] = slaveAddress;
            request[1] = 0x10; // 写多个寄存器
            request[2] = (byte)(startAddress >> 8);
            request[3] = (byte)(startAddress & 0xFF);
            request[4] = 0x00; // 寄存器数量高字节
            request[5] = 0x02; // 寄存器数量低字节（2个）
            request[6] = 0x04; // 字节数（4字节）

            // 32位整数分解为2个16位寄存器（高字在前）
            request[7] = (byte)(value >> 24);
            request[8] = (byte)(value >> 16);
            request[9] = (byte)(value >> 8);
            request[10] = (byte)(value & 0xFF);

            ushort crc = CalculateCrc16(request, 0, 11);
            request[11] = (byte)(crc & 0xFF);
            request[12] = (byte)(crc >> 8);

            return request;
        }

        /// <summary>
        /// 读取配置参数（32位整数）
        /// </summary>
        public async Task<int> ReadConfigParameterAsync(ushort address)
        {
            if (_isDisconnecting)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

            return await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                    // 读取2个寄存器（32位整数）
                    byte[] request = BuildReadRequest(_slaveAddress, address, 2);
                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    // 读取响应（3字节头 + 4字节数据 + 2字节CRC）
                    int expectedLength = 9;
                    byte[] response = new byte[expectedLength];
                    int bytesRead = _serialPort.Read(response, 0, expectedLength);

                    if (bytesRead < expectedLength)
                        throw new ModbusException(ModbusErrorType.IncompleteResponse,
                            $"响应数据不完整: 期望{expectedLength}字节, 实际{bytesRead}字节");

                    if (response[0] != _slaveAddress)
                        throw new ModbusException(ModbusErrorType.SlaveAddressMismatch,
                            $"从机地址不匹配", _slaveAddress, address);

                    if (response[1] != 0x03)
                        throw new ModbusException(ModbusErrorType.InvalidFunctionCode,
                            $"功能码错误", _slaveAddress, address);

                    // 解析两个寄存器为32位整数（高字在前）
                    int value = (response[3] << 24) | (response[4] << 16) |
                               (response[5] << 8) | response[6];
                    return value;
                }
            });
        }

        /// <summary>
        /// 写入配置参数（32位整数）
        /// </summary>
        public async Task WriteConfigParameterAsync(ushort address, int value)
        {
            if (_isDisconnecting)
                throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

            await Task.Run(() =>
            {
                lock (_lock)
                {
                    if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                        throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                    // 构建写2个寄存器的写入请求（32位整数）
                    byte[] request = BuildWriteTwoRegistersRequest(_slaveAddress, address, value);

                    _serialPort.DiscardInBuffer();
                    _serialPort.DiscardOutBuffer();
                    _serialPort.Write(request, 0, request.Length);

                    Thread.Sleep(20);

                    // 读取响应
                    byte[] response = new byte[8];
                    int bytesRead = _serialPort.Read(response, 0, 8);

                    if (bytesRead < 8 || response[1] != 0x10)
                        throw new ModbusException(ModbusErrorType.WriteError,
                            $"写入失败", _slaveAddress, address);
                }
            });
        }

        /// <summary>
        /// 保存配置参数到设备
        /// </summary>
        public async Task SaveConfigParametersAsync()
        {
            // 暂停后台读取
            PauseReading();
            await Task.Delay(AppConstants.Modbus.ClearChannelWaitTimeMs);

            try
            {
                await Task.Run(() =>
                {
                    lock (_lock)
                    {
                        if (_serialPort == null || !_serialPort.IsOpen || _isDisconnecting)
                            throw new ModbusException(ModbusErrorType.DeviceNotConnected, "未连接到设备");

                        SaveParametersToDevice();
                    }
                });
            }
            finally
            {
                // 恢复后台读取
                ResumeReading();
            }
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