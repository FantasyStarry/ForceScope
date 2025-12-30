using System.IO.Ports;

namespace ForceScope.Models
{
    /// <summary>
    /// 串口配置模型
    /// </summary>
    public class SerialPortConfig
    {
        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 9600;
        public int DataBits { get; set; } = 8;
        public StopBits StopBits { get; set; } = StopBits.One;
        public Parity Parity { get; set; } = Parity.None;
        public byte SlaveAddress { get; set; } = 1;
    }
}
