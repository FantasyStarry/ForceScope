using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ForceScope.Models
{
    /// <summary>
    /// 传感器通道数据
    /// </summary>
    public class SensorChannelData : INotifyPropertyChanged
    {
        private string _channelName = string.Empty;
        private double _value;
        private string _unit = string.Empty;
        private double _mvPerV;
        private ushort _lAddress;
        private ushort _mvVLAddress;

        /// <summary>
        /// 通道名称 (Fx, Fy, Fz, Mx, My, Mz)
        /// </summary>
        public string ChannelName
        {
            get => _channelName;
            set
            {
                if (_channelName != value)
                {
                    _channelName = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 力值/扭矩值 (经过小数点换算)
        /// </summary>
        public double Value
        {
            get => _value;
            set
            {
                if (Math.Abs(_value - value) > 0.000001)
                {
                    _value = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 力值单位或扭矩单位
        /// </summary>
        public string Unit
        {
            get => _unit;
            set
            {
                if (_unit != value)
                {
                    _unit = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 原始信号 mV/V
        /// </summary>
        public double MvPerV
        {
            get => _mvPerV;
            set
            {
                if (Math.Abs(_mvPerV - value) > 0.000001)
                {
                    _mvPerV = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// L地址
        /// </summary>
        public ushort LAddress
        {
            get => _lAddress;
            set
            {
                if (_lAddress != value)
                {
                    _lAddress = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// mV/V L地址
        /// </summary>
        public ushort MvVLAddress
        {
            get => _mvVLAddress;
            set
            {
                if (_mvVLAddress != value)
                {
                    _mvVLAddress = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// 传感器实时数据
    /// </summary>
    public class SensorRealtimeData
    {
        /// <summary>
        /// 力值小数点位数 (默认2)
        /// </summary>
        public int ForceDecimalPlaces { get; set; } = 2;

        /// <summary>
        /// 扭矩小数点位数 (默认3)
        /// </summary>
        public int TorqueDecimalPlaces { get; set; } = 3;

        /// <summary>
        /// x轴力值 (原始寄存器值)
        /// </summary>
        public int FxRaw { get; set; }

        /// <summary>
        /// y轴力值 (原始寄存器值)
        /// </summary>
        public int FyRaw { get; set; }

        /// <summary>
        /// z轴力值 (原始寄存器值)
        /// </summary>
        public int FzRaw { get; set; }

        /// <summary>
        /// x轴扭矩 (原始寄存器值)
        /// </summary>
        public int MxRaw { get; set; }

        /// <summary>
        /// y轴扭矩 (原始寄存器值)
        /// </summary>
        public int MyRaw { get; set; }

        /// <summary>
        /// z轴扭矩 (原始寄存器值)
        /// </summary>
        public int MzRaw { get; set; }

        /// <summary>
        /// Fx mV/V (原始寄存器值)
        /// </summary>
        public int FxMvVRaw { get; set; }

        /// <summary>
        /// Fy mV/V (原始寄存器值)
        /// </summary>
        public int FyMvVRaw { get; set; }

        /// <summary>
        /// Fz mV/V (原始寄存器值)
        /// </summary>
        public int FzMvVRaw { get; set; }

        /// <summary>
        /// Mx mV/V (原始寄存器值)
        /// </summary>
        public int MxMvVRaw { get; set; }

        /// <summary>
        /// My mV/V (原始寄存器值)
        /// </summary>
        public int MyMvVRaw { get; set; }

        /// <summary>
        /// Mz mV/V (原始寄存器值)
        /// </summary>
        public int MzMvVRaw { get; set; }
    }
}
