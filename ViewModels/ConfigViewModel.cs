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
                await _modbusService.SaveConfigParametersAsync();
                StatusMessage = "配置保存成功";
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
            }
        }
    }
}
