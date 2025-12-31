using CommunityToolkit.Mvvm.ComponentModel;

namespace ForceScope.Models
{
    /// <summary>
    /// 配置参数数据模型
    /// 对应嵌入式传感器的完整配置参数
    /// </summary>
    public partial class ConfigData : ObservableObject
    {
        #region 清零与跟踪设置

        [ObservableProperty]
        private int _powerOnClearSwitch;

        [ObservableProperty]
        private int _powerOnClearRange = 500;

        [ObservableProperty]
        private int _zeroTrackingSwitch;

        [ObservableProperty]
        private int _zeroTrackingRange = 10;

        #endregion

        #region 滤波与稳定设置

        [ObservableProperty]
        private int _stabilityCondition = 2;

        [ObservableProperty]
        private int _kalmanFilterLevel;

        [ObservableProperty]
        private int _arithmeticFilterLevel = 1008;

        [ObservableProperty]
        private int _firFilterLevel;

        #endregion

        #region 系统信息

        [ObservableProperty]
        private int _firmwareVersion;

        #endregion

        #region 采集设置

        [ObservableProperty]
        private int _acquisitionSpeed = 1;

        [ObservableProperty]
        private int _forceUnit = 5;

        [ObservableProperty]
        private int _torqueUnit = 7;

        [ObservableProperty]
        private int _forceDecimalPlaces = 2;

        [ObservableProperty]
        private int _torqueDecimalPlaces = 3;

        #endregion

        #region 温度补偿

        [ObservableProperty]
        private int _temperatureCompensationSwitch;

        #endregion

        #region 通信协议设置

        [ObservableProperty]
        private int _rs485Protocol = 1;

        [ObservableProperty]
        private int _rs485BaudRate = 6;

        [ObservableProperty]
        private int _modbusDataFormat;

        [ObservableProperty]
        private int _modbusPacketInterval = 2;

        [ObservableProperty]
        private int _modbusSlaveAddress = 1;

        [ObservableProperty]
        private int _activeUploadInterval = 10;

        #endregion

        #region 修正系数设置

        [ObservableProperty]
        private int _correctionK1;

        [ObservableProperty]
        private int _correctionK2;

        [ObservableProperty]
        private int _correctionK3;

        [ObservableProperty]
        private int _correctionK4;

        [ObservableProperty]
        private int _correctionK5;

        [ObservableProperty]
        private int _correctionK6;

        #endregion
    }
}
