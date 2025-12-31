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
        private bool _powerOnClearSwitchDirty;

        [ObservableProperty]
        private int _powerOnClearRange = 500;
        [ObservableProperty]
        private bool _powerOnClearRangeDirty;

        [ObservableProperty]
        private int _zeroTrackingSwitch;
        [ObservableProperty]
        private bool _zeroTrackingSwitchDirty;

        [ObservableProperty]
        private int _zeroTrackingRange = 10;
        [ObservableProperty]
        private bool _zeroTrackingRangeDirty;

        #endregion

        #region 滤波与稳定设置

        [ObservableProperty]
        private int _stabilityCondition = 2;
        [ObservableProperty]
        private bool _stabilityConditionDirty;

        [ObservableProperty]
        private int _kalmanFilterLevel;
        [ObservableProperty]
        private bool _kalmanFilterLevelDirty;

        [ObservableProperty]
        private int _arithmeticFilterLevel = 1008;
        [ObservableProperty]
        private bool _arithmeticFilterLevelDirty;

        [ObservableProperty]
        private int _firFilterLevel;
        [ObservableProperty]
        private bool _firFilterLevelDirty;

        #endregion

        #region 系统信息

        [ObservableProperty]
        private int _firmwareVersion;
        // 固件版本只读，不需要脏标记

        #endregion

        #region 采集设置

        [ObservableProperty]
        private int _acquisitionSpeed = 1;
        [ObservableProperty]
        private bool _acquisitionSpeedDirty;

        [ObservableProperty]
        private int _forceUnit = 5;
        [ObservableProperty]
        private bool _forceUnitDirty;

        [ObservableProperty]
        private int _torqueUnit = 7;
        [ObservableProperty]
        private bool _torqueUnitDirty;

        [ObservableProperty]
        private int _forceDecimalPlaces = 2;
        [ObservableProperty]
        private bool _forceDecimalPlacesDirty;

        [ObservableProperty]
        private int _torqueDecimalPlaces = 3;
        [ObservableProperty]
        private bool _torqueDecimalPlacesDirty;

        #endregion

        #region 温度补偿

        [ObservableProperty]
        private int _temperatureCompensationSwitch;
        [ObservableProperty]
        private bool _temperatureCompensationSwitchDirty;

        #endregion

        #region 通信协议设置

        [ObservableProperty]
        private int _rs485Protocol = 1;
        [ObservableProperty]
        private bool _rs485ProtocolDirty;

        [ObservableProperty]
        private int _rs485BaudRate = 6;
        [ObservableProperty]
        private bool _rs485BaudRateDirty;

        [ObservableProperty]
        private int _modbusDataFormat;
        [ObservableProperty]
        private bool _modbusDataFormatDirty;

        [ObservableProperty]
        private int _modbusPacketInterval = 2;
        [ObservableProperty]
        private bool _modbusPacketIntervalDirty;

        [ObservableProperty]
        private int _modbusSlaveAddress = 1;
        [ObservableProperty]
        private bool _modbusSlaveAddressDirty;

        [ObservableProperty]
        private int _activeUploadInterval = 10;
        [ObservableProperty]
        private bool _activeUploadIntervalDirty;

        #endregion

        #region 修正系数设置

        [ObservableProperty]
        private int _correctionK1;
        [ObservableProperty]
        private bool _correctionK1Dirty;

        [ObservableProperty]
        private int _correctionK2;
        [ObservableProperty]
        private bool _correctionK2Dirty;

        [ObservableProperty]
        private int _correctionK3;
        [ObservableProperty]
        private bool _correctionK3Dirty;

        [ObservableProperty]
        private int _correctionK4;
        [ObservableProperty]
        private bool _correctionK4Dirty;

        [ObservableProperty]
        private int _correctionK5;
        [ObservableProperty]
        private bool _correctionK5Dirty;

        [ObservableProperty]
        private int _correctionK6;
        [ObservableProperty]
        private bool _correctionK6Dirty;

        #endregion

        #region 脏标记变更处理

        partial void OnPowerOnClearSwitchDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnPowerOnClearRangeDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnZeroTrackingSwitchDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnZeroTrackingRangeDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnStabilityConditionDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnKalmanFilterLevelDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnArithmeticFilterLevelDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnFirFilterLevelDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnAcquisitionSpeedDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnForceUnitDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnTorqueUnitDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnForceDecimalPlacesDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnTorqueDecimalPlacesDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnTemperatureCompensationSwitchDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnRs485ProtocolDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnRs485BaudRateDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnModbusDataFormatDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnModbusPacketIntervalDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnModbusSlaveAddressDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnActiveUploadIntervalDirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK1DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK2DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK3DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK4DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK5DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        partial void OnCorrectionK6DirtyChanged(bool value)
        {
            UpdateHasAnyChanges();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 清除所有脏标记
        /// </summary>
        public void ClearDirtyFlags()
        {
            PowerOnClearSwitchDirty = false;
            PowerOnClearRangeDirty = false;
            ZeroTrackingSwitchDirty = false;
            ZeroTrackingRangeDirty = false;
            StabilityConditionDirty = false;
            KalmanFilterLevelDirty = false;
            ArithmeticFilterLevelDirty = false;
            FirFilterLevelDirty = false;
            AcquisitionSpeedDirty = false;
            ForceUnitDirty = false;
            TorqueUnitDirty = false;
            ForceDecimalPlacesDirty = false;
            TorqueDecimalPlacesDirty = false;
            TemperatureCompensationSwitchDirty = false;
            Rs485ProtocolDirty = false;
            Rs485BaudRateDirty = false;
            ModbusDataFormatDirty = false;
            ModbusPacketIntervalDirty = false;
            ModbusSlaveAddressDirty = false;
            ActiveUploadIntervalDirty = false;
            CorrectionK1Dirty = false;
            CorrectionK2Dirty = false;
            CorrectionK3Dirty = false;
            CorrectionK4Dirty = false;
            CorrectionK5Dirty = false;
            CorrectionK6Dirty = false;

            UpdateHasAnyChanges();
        }

        /// <summary>
        /// 检查是否有任何修改
        /// </summary>
        [ObservableProperty]
        private bool _hasAnyChanges;

        /// <summary>
        /// 更新HasAnyChanges状态
        /// </summary>
        private void UpdateHasAnyChanges()
        {
            bool hasChanges = PowerOnClearSwitchDirty ||
                   PowerOnClearRangeDirty ||
                   ZeroTrackingSwitchDirty ||
                   ZeroTrackingRangeDirty ||
                   StabilityConditionDirty ||
                   KalmanFilterLevelDirty ||
                   ArithmeticFilterLevelDirty ||
                   FirFilterLevelDirty ||
                   AcquisitionSpeedDirty ||
                   ForceUnitDirty ||
                   TorqueUnitDirty ||
                   ForceDecimalPlacesDirty ||
                   TorqueDecimalPlacesDirty ||
                   TemperatureCompensationSwitchDirty ||
                   Rs485ProtocolDirty ||
                   Rs485BaudRateDirty ||
                   ModbusDataFormatDirty ||
                   ModbusPacketIntervalDirty ||
                   ModbusSlaveAddressDirty ||
                   ActiveUploadIntervalDirty ||
                   CorrectionK1Dirty ||
                   CorrectionK2Dirty ||
                   CorrectionK3Dirty ||
                   CorrectionK4Dirty ||
                   CorrectionK5Dirty ||
                   CorrectionK6Dirty;

            if (HasAnyChanges != hasChanges)
            {
                HasAnyChanges = hasChanges;
            }
        }

        #endregion
    }
}