using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ForceScope.Models
{
    public class SensorChannelData : INotifyPropertyChanged
    {
        private string _channelName = string.Empty;
        private double _value;
        private string _unit = string.Empty;
        private double _mvPerV;
        private ushort _lAddress;
        private ushort _mvVLAddress;
        
        private string? _cachedValueString;
        private string? _cachedMvPerVString;
        
        // 用于批量更新时抑制通知
        private bool _suppressNotifications = false;

        public string ChannelName
        {
            get => _channelName;
            set
            {
                if (_channelName != value)
                {
                    _channelName = value;
                    if (!_suppressNotifications)
                        OnPropertyChanged();
                }
            }
        }

        public double Value
        {
            get => _value;
            set
            {
                if (Math.Abs(_value - value) > 1e-9)
                {
                    _value = value;
                    _cachedValueString = null;
                    if (!_suppressNotifications)
                    {
                        OnPropertyChanged();
                        OnPropertyChanged(nameof(ValueDisplay));
                    }
                }
            }
        }
        
        public string ValueDisplay => _cachedValueString ??= _value.ToString("F0");

        public string Unit
        {
            get => _unit;
            set
            {
                if (_unit != value)
                {
                    _unit = value;
                    if (!_suppressNotifications)
                        OnPropertyChanged();
                }
            }
        }

        public double MvPerV
        {
            get => _mvPerV;
            set
            {
                if (Math.Abs(_mvPerV - value) > 1e-9)
                {
                    _mvPerV = value;
                    _cachedMvPerVString = null;
                    if (!_suppressNotifications)
                    {
                        OnPropertyChanged();
                        OnPropertyChanged(nameof(MvPerVDisplay));
                    }
                }
            }
        }
        
        public string MvPerVDisplay => _cachedMvPerVString ??= _mvPerV.ToString("F0");

        public ushort LAddress
        {
            get => _lAddress;
            set
            {
                if (_lAddress != value)
                {
                    _lAddress = value;
                    if (!_suppressNotifications)
                        OnPropertyChanged();
                }
            }
        }

        public ushort MvVLAddress
        {
            get => _mvVLAddress;
            set
            {
                if (_mvVLAddress != value)
                {
                    _mvVLAddress = value;
                    if (!_suppressNotifications)
                        OnPropertyChanged();
                }
            }
        }
        
        /// <summary>
        /// 批量更新 Value 和 MvPerV，只触发一次通知
        /// 大幅减少 PropertyChanged 事件数量，提升 UI 性能
        /// </summary>
        public void UpdateValues(double value, double mvPerV)
        {
            bool valueChanged = Math.Abs(_value - value) > 1e-9;
            bool mvPerVChanged = Math.Abs(_mvPerV - mvPerV) > 1e-9;
            
            if (!valueChanged && !mvPerVChanged)
                return;
            
            // 抑制单独的通知
            _suppressNotifications = true;
            
            if (valueChanged)
            {
                _value = value;
                _cachedValueString = null;
            }
            
            if (mvPerVChanged)
            {
                _mvPerV = mvPerV;
                _cachedMvPerVString = null;
            }
            
            _suppressNotifications = false;
            
            // 批量触发一次刷新通知
            // 使用 null 或 string.Empty 触发所有绑定刷新
            OnPropertyChanged(string.Empty);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class SensorRealtimeData
    {
        public int ForceDecimalPlaces { get; set; } = 2;
        public int TorqueDecimalPlaces { get; set; } = 3;
        public int FxRaw { get; set; }
        public int FyRaw { get; set; }
        public int FzRaw { get; set; }
        public int MxRaw { get; set; }
        public int MyRaw { get; set; }
        public int MzRaw { get; set; }
        public int FxMvVRaw { get; set; }
        public int FyMvVRaw { get; set; }
        public int FzMvVRaw { get; set; }
        public int MxMvVRaw { get; set; }
        public int MyMvVRaw { get; set; }
        public int MzMvVRaw { get; set; }
    }
}