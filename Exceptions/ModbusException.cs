namespace ForceScope.Exceptions
{
    /// <summary>
    /// Modbus通信异常基类
    /// 提供更详细的异常信息和错误分类
    /// </summary>
    public class ModbusException : Exception
    {
        /// <summary>
        /// 异常类型
        /// </summary>
        public ModbusErrorType ErrorType { get; }

        /// <summary>
        /// 从机地址
        /// </summary>
        public byte? SlaveAddress { get; }

        /// <summary>
        /// 寄存器地址
        /// </summary>
        public ushort? RegisterAddress { get; }

        public ModbusException(string message) : base(message)
        {
            ErrorType = ModbusErrorType.Unknown;
        }

        public ModbusException(string message, Exception innerException) 
            : base(message, innerException)
        {
            ErrorType = ModbusErrorType.Unknown;
        }

        public ModbusException(ModbusErrorType errorType, string message) 
            : base(message)
        {
            ErrorType = errorType;
        }

        public ModbusException(ModbusErrorType errorType, string message, byte slaveAddress, ushort registerAddress) 
            : base(message)
        {
            ErrorType = errorType;
            SlaveAddress = slaveAddress;
            RegisterAddress = registerAddress;
        }

        public override string ToString()
        {
            var info = $"ModbusException [{ErrorType}]: {Message}";
            if (SlaveAddress.HasValue)
                info += $", SlaveAddress={SlaveAddress.Value}";
            if (RegisterAddress.HasValue)
                info += $", RegisterAddress={RegisterAddress.Value}";
            return info;
        }
    }

    /// <summary>
    /// Modbus错误类型枚举
    /// </summary>
    public enum ModbusErrorType
    {
        /// <summary>
        /// 未知错误
        /// </summary>
        Unknown,

        /// <summary>
        /// 连接错误
        /// </summary>
        ConnectionError,

        /// <summary>
        /// 超时错误
        /// </summary>
        TimeoutError,

        /// <summary>
        /// CRC校验错误
        /// </summary>
        CrcError,

        /// <summary>
        /// 从机地址不匹配
        /// </summary>
        SlaveAddressMismatch,

        /// <summary>
        /// 功能码错误
        /// </summary>
        FunctionCodeError,

        /// <summary>
        /// 无效的功能码
        /// </summary>
        InvalidFunctionCode,

        /// <summary>
        /// 响应数据不完整
        /// </summary>
        IncompleteResponse,

        /// <summary>
        /// 设备未连接
        /// </summary>
        DeviceNotConnected,

        /// <summary>
        /// 读取错误
        /// </summary>
        ReadError,

        /// <summary>
        /// 写入错误
        /// </summary>
        WriteError,

        /// <summary>
        /// 配置错误
        /// </summary>
        ConfigurationError
    }

    /// <summary>
    /// 连接异常
    /// </summary>
    public class ConnectionException : ModbusException
    {
        public ConnectionException(string message) 
            : base(ModbusErrorType.ConnectionError, message)
        {
        }

        public ConnectionException(string message, Exception innerException) 
            : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// CRC校验异常
    /// </summary>
    public class CrcValidationException : ModbusException
    {
        public ushort ExpectedCrc { get; }
        public ushort ActualCrc { get; }

        public CrcValidationException(ushort expected, ushort actual, byte slaveAddress, ushort registerAddress) 
            : base(ModbusErrorType.CrcError, 
                  $"CRC校验失败: 期望值={expected:X4}, 实际值={actual:X4}", 
                  slaveAddress, 
                  registerAddress)
        {
            ExpectedCrc = expected;
            ActualCrc = actual;
        }
    }

    /// <summary>
    /// 响应超时异常
    /// </summary>
    public class ResponseTimeoutException : ModbusException
    {
        public int TimeoutMs { get; }

        public ResponseTimeoutException(int timeoutMs, byte slaveAddress, ushort registerAddress) 
            : base(ModbusErrorType.TimeoutError, 
                  $"响应超时: {timeoutMs}ms", 
                  slaveAddress, 
                  registerAddress)
        {
            TimeoutMs = timeoutMs;
        }
    }
}
