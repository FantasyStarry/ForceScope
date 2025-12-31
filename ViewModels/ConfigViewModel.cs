using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Constants;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// 配置页面视图模型
    /// </summary>
    public partial class ConfigViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;
        private CancellationTokenSource? _writeDebounceCts;
        private const int WriteDebounceDelayMs = 500;

        [ObservableProperty]
        private ConfigData _configData = new();

        [ObservableProperty]
        private bool _isConnected;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        public ConfigViewModel(IModbusService modbusService)
        {
            _modbusService = modbusService;

            // 订阅配置数据变更，触发防抖写入
            _configData.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName != null && e.PropertyName.EndsWith("Dirty"))
                {
                    ScheduleWriteDirtyParameters();
                }
            };
        }

        /// <summary>
        /// 从设备读取所有配置参数
        /// </summary>
        [RelayCommand]
        private async Task ReadAllConfigAsync()
        {
            if (!_modbusService.IsConnected)
            {
                StatusMessage = "错误：设备未连接";
                return;
            }

            IsLoading = true;
            StatusMessage = "正在读取配置...";

            try
            {
                // 暂停后台数据读取
                _modbusService.PauseReading();
                await Task.Delay(100);
            
                // 读取清零与跟踪设置
                ConfigData.PowerOnClearSwitch = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearSwitch);
                await Task.Delay(10);
                ConfigData.PowerOnClearRange = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearRange);
                await Task.Delay(10);
                ConfigData.ZeroTrackingSwitch = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingSwitch);
                await Task.Delay(10);
                ConfigData.ZeroTrackingRange = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingRange);
                await Task.Delay(10);
            
                // 读取滚波与稳定设置
                ConfigData.StabilityCondition = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.StabilityCondition);
                await Task.Delay(10);
                ConfigData.KalmanFilterLevel = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.KalmanFilterLevel);
                await Task.Delay(10);
                ConfigData.ArithmeticFilterLevel = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ArithmeticFilterLevel);
                await Task.Delay(10);
                ConfigData.FirFilterLevel = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.FirFilterLevel);
                await Task.Delay(10);
            
                // 读取系统信息
                ConfigData.FirmwareVersion = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.FirmwareVersion);
                await Task.Delay(10);
            
                // 读取采集设置
                ConfigData.AcquisitionSpeed = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.AcquisitionSpeed);
                await Task.Delay(10);
                ConfigData.ForceUnit = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ForceUnit);
                await Task.Delay(10);
                ConfigData.TorqueUnit = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.TorqueUnit);
                await Task.Delay(10);
                ConfigData.ForceDecimalPlaces = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ForceDecimalPlaces);
                await Task.Delay(10);
                ConfigData.TorqueDecimalPlaces = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.TorqueDecimalPlaces);
                await Task.Delay(10);
            
                // 读取温度补偿
                ConfigData.TemperatureCompensationSwitch = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.TemperatureCompensationSwitch);
                await Task.Delay(10);
            
                // 读取通信协议设置
                ConfigData.Rs485Protocol = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.Rs485Protocol);
                await Task.Delay(10);
                ConfigData.Rs485BaudRate = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.Rs485BaudRate);
                await Task.Delay(10);
                ConfigData.ModbusDataFormat = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ModbusDataFormat);
                await Task.Delay(10);
                ConfigData.ModbusPacketInterval = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ModbusPacketInterval);
                await Task.Delay(10);
                ConfigData.ModbusSlaveAddress = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ModbusSlaveAddress);
                await Task.Delay(10);
                ConfigData.ActiveUploadInterval = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.ActiveUploadInterval);
                await Task.Delay(10);
            
                // 读取修正系数设置
                ConfigData.CorrectionK1 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK1);
                await Task.Delay(10);
                ConfigData.CorrectionK2 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK2);
                await Task.Delay(10);
                ConfigData.CorrectionK3 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK3);
                await Task.Delay(10);
                ConfigData.CorrectionK4 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK4);
                await Task.Delay(10);
                ConfigData.CorrectionK5 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK5);
                await Task.Delay(10);
                ConfigData.CorrectionK6 = await _modbusService.ReadConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK6);

                StatusMessage = "配置读取成功";
                ConfigData.ClearDirtyFlags();
            }
            catch (Exception ex)
            {
                StatusMessage = $"读取失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"读取配置失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                // 恢复后台数据读取
                _modbusService.ResumeReading();
            }
        }

        /// <summary>
        /// 调度防抖写入
        /// </summary>
        private void ScheduleWriteDirtyParameters()
        {
            if (!_modbusService.IsConnected)
                return;

            // 取消之前的写入任务
            _writeDebounceCts?.Cancel();
            _writeDebounceCts = new CancellationTokenSource();

            Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(WriteDebounceDelayMs, _writeDebounceCts.Token);
                    if (!_writeDebounceCts.Token.IsCancellationRequested)
                    {
                        await WriteDirtyParametersAsync();
                    }
                }
                catch (OperationCanceledException)
                {
                    // 正常取消，忽略
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"防抖写入失败: {ex.Message}");
                }
            }, _writeDebounceCts.Token);
        }

        /// <summary>
        /// 只写入被修改的参数
        /// </summary>
        private async Task WriteDirtyParametersAsync()
        {
            if (!_modbusService.IsConnected || !ConfigData.HasAnyChanges)
                return;

            try
            {
                // 暂停后台数据读取
                _modbusService.PauseReading();
                await Task.Delay(50);

                int writeCount = 0;

                // 写入清零与跟踪设置
                if (ConfigData.PowerOnClearSwitchDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearSwitch, ConfigData.PowerOnClearSwitch);
                    ConfigData.PowerOnClearSwitchDirty = false;
                    writeCount++;
                }
                if (ConfigData.PowerOnClearRangeDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearRange, ConfigData.PowerOnClearRange);
                    ConfigData.PowerOnClearRangeDirty = false;
                    writeCount++;
                }
                if (ConfigData.ZeroTrackingSwitchDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingSwitch, ConfigData.ZeroTrackingSwitch);
                    ConfigData.ZeroTrackingSwitchDirty = false;
                    writeCount++;
                }
                if (ConfigData.ZeroTrackingRangeDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingRange, ConfigData.ZeroTrackingRange);
                    ConfigData.ZeroTrackingRangeDirty = false;
                    writeCount++;
                }

                // 写入滤波与稳定设置
                if (ConfigData.StabilityConditionDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.StabilityCondition, ConfigData.StabilityCondition);
                    ConfigData.StabilityConditionDirty = false;
                    writeCount++;
                }
                if (ConfigData.KalmanFilterLevelDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.KalmanFilterLevel, ConfigData.KalmanFilterLevel);
                    ConfigData.KalmanFilterLevelDirty = false;
                    writeCount++;
                }
                if (ConfigData.ArithmeticFilterLevelDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ArithmeticFilterLevel, ConfigData.ArithmeticFilterLevel);
                    ConfigData.ArithmeticFilterLevelDirty = false;
                    writeCount++;
                }
                if (ConfigData.FirFilterLevelDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.FirFilterLevel, ConfigData.FirFilterLevel);
                    ConfigData.FirFilterLevelDirty = false;
                    writeCount++;
                }

                // 写入采集设置
                if (ConfigData.AcquisitionSpeedDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.AcquisitionSpeed, ConfigData.AcquisitionSpeed);
                    ConfigData.AcquisitionSpeedDirty = false;
                    writeCount++;
                }
                if (ConfigData.ForceUnitDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceUnit, ConfigData.ForceUnit);
                    ConfigData.ForceUnitDirty = false;
                    writeCount++;
                }
                if (ConfigData.TorqueUnitDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueUnit, ConfigData.TorqueUnit);
                    ConfigData.TorqueUnitDirty = false;
                    writeCount++;
                }
                if (ConfigData.ForceDecimalPlacesDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceDecimalPlaces, ConfigData.ForceDecimalPlaces);
                    ConfigData.ForceDecimalPlacesDirty = false;
                    writeCount++;
                }
                if (ConfigData.TorqueDecimalPlacesDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueDecimalPlaces, ConfigData.TorqueDecimalPlaces);
                    ConfigData.TorqueDecimalPlacesDirty = false;
                    writeCount++;
                }

                // 写入温度补偿
                if (ConfigData.TemperatureCompensationSwitchDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TemperatureCompensationSwitch, ConfigData.TemperatureCompensationSwitch);
                    ConfigData.TemperatureCompensationSwitchDirty = false;
                    writeCount++;
                }

                // 写入通信协议设置
                if (ConfigData.Rs485ProtocolDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485Protocol, ConfigData.Rs485Protocol);
                    ConfigData.Rs485ProtocolDirty = false;
                    writeCount++;
                }
                if (ConfigData.Rs485BaudRateDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485BaudRate, ConfigData.Rs485BaudRate);
                    ConfigData.Rs485BaudRateDirty = false;
                    writeCount++;
                }
                if (ConfigData.ModbusDataFormatDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusDataFormat, ConfigData.ModbusDataFormat);
                    ConfigData.ModbusDataFormatDirty = false;
                    writeCount++;
                }
                if (ConfigData.ModbusPacketIntervalDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusPacketInterval, ConfigData.ModbusPacketInterval);
                    ConfigData.ModbusPacketIntervalDirty = false;
                    writeCount++;
                }
                if (ConfigData.ModbusSlaveAddressDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusSlaveAddress, ConfigData.ModbusSlaveAddress);
                    ConfigData.ModbusSlaveAddressDirty = false;
                    writeCount++;
                }
                if (ConfigData.ActiveUploadIntervalDirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ActiveUploadInterval, ConfigData.ActiveUploadInterval);
                    ConfigData.ActiveUploadIntervalDirty = false;
                    writeCount++;
                }

                // 写入修正系数设置
                if (ConfigData.CorrectionK1Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK1, ConfigData.CorrectionK1);
                    ConfigData.CorrectionK1Dirty = false;
                    writeCount++;
                }
                if (ConfigData.CorrectionK2Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK2, ConfigData.CorrectionK2);
                    ConfigData.CorrectionK2Dirty = false;
                    writeCount++;
                }
                if (ConfigData.CorrectionK3Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK3, ConfigData.CorrectionK3);
                    ConfigData.CorrectionK3Dirty = false;
                    writeCount++;
                }
                if (ConfigData.CorrectionK4Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK4, ConfigData.CorrectionK4);
                    ConfigData.CorrectionK4Dirty = false;
                    writeCount++;
                }
                if (ConfigData.CorrectionK5Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK5, ConfigData.CorrectionK5);
                    ConfigData.CorrectionK5Dirty = false;
                    writeCount++;
                }
                if (ConfigData.CorrectionK6Dirty)
                {
                    await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK6, ConfigData.CorrectionK6);
                    ConfigData.CorrectionK6Dirty = false;
                    writeCount++;
                }

                if (writeCount > 0)
                {
                    StatusMessage = $"已更新 {writeCount} 个参数（未保存）";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"写入失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"写入脏参数失败: {ex.Message}");
            }
            finally
            {
                // 恢复后台数据读取
                _modbusService.ResumeReading();
            }
        }

        /// <summary>
        /// 将所有配置参数写入设备
        /// </summary>
        [RelayCommand]
        private async Task WriteAllConfigAsync()
        {
            if (!_modbusService.IsConnected)
            {
                StatusMessage = "错误：设备未连接";
                return;
            }

            var result = MessageBox.Show(
                "确认要将当前配置写入设备吗？\n写入后需要保存才能生效。",
                "确认写入",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            StatusMessage = "正在写入配置...";

            try
            {
                // 暂停后台数据读取
                _modbusService.PauseReading();
                await Task.Delay(50);

                // 写入清零与跟踪设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearSwitch, ConfigData.PowerOnClearSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearRange, ConfigData.PowerOnClearRange);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingSwitch, ConfigData.ZeroTrackingSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingRange, ConfigData.ZeroTrackingRange);

                // 写入滤波与稳定设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.StabilityCondition, ConfigData.StabilityCondition);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.KalmanFilterLevel, ConfigData.KalmanFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ArithmeticFilterLevel, ConfigData.ArithmeticFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.FirFilterLevel, ConfigData.FirFilterLevel);

                // 写入采集设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.AcquisitionSpeed, ConfigData.AcquisitionSpeed);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceUnit, ConfigData.ForceUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueUnit, ConfigData.TorqueUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceDecimalPlaces, ConfigData.ForceDecimalPlaces);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueDecimalPlaces, ConfigData.TorqueDecimalPlaces);

                // 写入温度补偿
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TemperatureCompensationSwitch, ConfigData.TemperatureCompensationSwitch);

                // 写入通信协议设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485Protocol, ConfigData.Rs485Protocol);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485BaudRate, ConfigData.Rs485BaudRate);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusDataFormat, ConfigData.ModbusDataFormat);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusPacketInterval, ConfigData.ModbusPacketInterval);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusSlaveAddress, ConfigData.ModbusSlaveAddress);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ActiveUploadInterval, ConfigData.ActiveUploadInterval);

                // 写入修正系数设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK1, ConfigData.CorrectionK1);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK2, ConfigData.CorrectionK2);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK3, ConfigData.CorrectionK3);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK4, ConfigData.CorrectionK4);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK5, ConfigData.CorrectionK5);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK6, ConfigData.CorrectionK6);

                StatusMessage = "配置写入成功，请点击保存按钮";
            }
            catch (Exception ex)
            {
                StatusMessage = $"写入失败: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"写入配置失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                // 恢复后台数据读取
                _modbusService.ResumeReading();
            }
        }

        /// <summary>
        /// 写入并保存配置到设备
        /// </summary>
        [RelayCommand]
        private async Task WriteAndSaveConfigAsync()
        {
            if (!_modbusService.IsConnected)
            {
                StatusMessage = "错误：设备未连接";
                return;
            }

            var result = MessageBox.Show(
                "确认要将当前配置写入并保存到设备吗？\n保存后配置将永久生效。",
                "确认写入并保存",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            StatusMessage = "正在写入配置...";

            try
            {
                // 暂停后台数据读取
                _modbusService.PauseReading();
                await Task.Delay(50);

                // 写入清零与跟踪设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearSwitch, ConfigData.PowerOnClearSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearRange, ConfigData.PowerOnClearRange);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingSwitch, ConfigData.ZeroTrackingSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingRange, ConfigData.ZeroTrackingRange);

                // 写入滤波与稳定设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.StabilityCondition, ConfigData.StabilityCondition);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.KalmanFilterLevel, ConfigData.KalmanFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ArithmeticFilterLevel, ConfigData.ArithmeticFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.FirFilterLevel, ConfigData.FirFilterLevel);

                // 写入采集设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.AcquisitionSpeed, ConfigData.AcquisitionSpeed);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceUnit, ConfigData.ForceUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueUnit, ConfigData.TorqueUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceDecimalPlaces, ConfigData.ForceDecimalPlaces);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueDecimalPlaces, ConfigData.TorqueDecimalPlaces);

                // 写入温度补偿
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TemperatureCompensationSwitch, ConfigData.TemperatureCompensationSwitch);

                // 写入通信协议设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485Protocol, ConfigData.Rs485Protocol);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485BaudRate, ConfigData.Rs485BaudRate);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusDataFormat, ConfigData.ModbusDataFormat);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusPacketInterval, ConfigData.ModbusPacketInterval);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusSlaveAddress, ConfigData.ModbusSlaveAddress);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ActiveUploadInterval, ConfigData.ActiveUploadInterval);

                // 写入修正系数设置
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK1, ConfigData.CorrectionK1);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK2, ConfigData.CorrectionK2);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK3, ConfigData.CorrectionK3);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK4, ConfigData.CorrectionK4);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK5, ConfigData.CorrectionK5);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.CorrectionK6, ConfigData.CorrectionK6);

                StatusMessage = "配置写入成功，正在保存...";

                // 保存配置
                await _modbusService.SaveConfigParametersAsync();
                StatusMessage = "配置写入并保存成功";
                MessageBox.Show("配置已成功写入并保存到设备！", "操作成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"操作失败: {ex.Message}";
                MessageBox.Show($"操作失败: {ex.Message}", "操作失败", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"写入并保存配置失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                // 恢复后台数据读取
                _modbusService.ResumeReading();
            }
        }

        /// <summary>
        /// 保存配置到设备
        /// </summary>
        [RelayCommand]
        private async Task SaveConfigAsync()
        {
            if (!_modbusService.IsConnected)
            {
                StatusMessage = "错误：设备未连接";
                return;
            }

            var result = MessageBox.Show(
                "确认要保存配置到设备吗？\n保存后配置将永久生效。",
                "确认保存",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            StatusMessage = "正在保存配置...";

            try
            {
                // 暂停后台数据读取
                _modbusService.PauseReading();
                await Task.Delay(50);

                await _modbusService.SaveConfigParametersAsync();
                StatusMessage = "配置保存成功";
                ConfigData.ClearDirtyFlags();
                MessageBox.Show("配置已成功保存到设备！", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"保存失败: {ex.Message}";
                MessageBox.Show($"保存失败: {ex.Message}", "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                System.Diagnostics.Debug.WriteLine($"保存配置失败: {ex.Message}");
            }
            finally
            {
                IsLoading = false;
                // 恢复后台数据读取
                _modbusService.ResumeReading();
            }
        }

        [RelayCommand]
        private async Task RestoreFactoryDefaultsAsync()
        {
            if (!_modbusService.IsConnected)
            {
                StatusMessage = "错误：设备未连接";
                return;
            }

            var result = MessageBox.Show(
                "确认要恢复出厂设置吗？\n此操作将把所有参数重置为默认值。",
                "确认恢复出厂设置",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            StatusMessage = "正在恢复出厂设置...";

            try
            {
                _modbusService.PauseReading();
                await Task.Delay(50);

                ConfigData.PowerOnClearSwitch = 0;
                ConfigData.PowerOnClearRange = 500;
                ConfigData.ZeroTrackingSwitch = 0;
                ConfigData.ZeroTrackingRange = 10;
                ConfigData.StabilityCondition = 2;
                ConfigData.KalmanFilterLevel = 0;
                ConfigData.ArithmeticFilterLevel = 1008;
                ConfigData.FirFilterLevel = 0;
                ConfigData.AcquisitionSpeed = 1;
                ConfigData.ForceUnit = 5;
                ConfigData.TorqueUnit = 7;
                ConfigData.ForceDecimalPlaces = 2;
                ConfigData.TorqueDecimalPlaces = 3;
                ConfigData.TemperatureCompensationSwitch = 0;
                ConfigData.Rs485Protocol = 1;
                ConfigData.Rs485BaudRate = 6;
                ConfigData.ModbusDataFormat = 0;
                ConfigData.ModbusPacketInterval = 2;
                ConfigData.ModbusSlaveAddress = 1;
                ConfigData.ActiveUploadInterval = 10;

                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearSwitch, ConfigData.PowerOnClearSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.PowerOnClearRange, ConfigData.PowerOnClearRange);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingSwitch, ConfigData.ZeroTrackingSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ZeroTrackingRange, ConfigData.ZeroTrackingRange);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.StabilityCondition, ConfigData.StabilityCondition);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.KalmanFilterLevel, ConfigData.KalmanFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ArithmeticFilterLevel, ConfigData.ArithmeticFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.FirFilterLevel, ConfigData.FirFilterLevel);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.AcquisitionSpeed, ConfigData.AcquisitionSpeed);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceUnit, ConfigData.ForceUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueUnit, ConfigData.TorqueUnit);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ForceDecimalPlaces, ConfigData.ForceDecimalPlaces);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TorqueDecimalPlaces, ConfigData.TorqueDecimalPlaces);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.TemperatureCompensationSwitch, ConfigData.TemperatureCompensationSwitch);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485Protocol, ConfigData.Rs485Protocol);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.Rs485BaudRate, ConfigData.Rs485BaudRate);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusDataFormat, ConfigData.ModbusDataFormat);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusPacketInterval, ConfigData.ModbusPacketInterval);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ModbusSlaveAddress, ConfigData.ModbusSlaveAddress);
                await _modbusService.WriteConfigParameterAsync(AppConstants.ConfigRegisters.ActiveUploadInterval, ConfigData.ActiveUploadInterval);

                StatusMessage = "出厂设置已恢复，请点击保存使配置永久生效";
                ConfigData.ClearDirtyFlags();
                MessageBox.Show("出厂设置已恢复！请点击保存配置按钮使配置永久生效。", "恢复成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusMessage = $"恢复失败: {ex.Message}";
                MessageBox.Show($"恢复出厂设置失败: {ex.Message}", "操作失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
                _modbusService.ResumeReading();
            }
        }
    }
}
