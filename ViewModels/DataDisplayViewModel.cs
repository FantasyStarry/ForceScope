using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ForceScope.Constants;
using ForceScope.Models;
using ForceScope.Services;
using ForceScope.Views;

namespace ForceScope.ViewModels
{
    public partial class DataDisplayViewModel : ViewModelBase
    {
        private readonly IModbusService? _modbusService;
        private readonly ConfigViewModel? _configViewModel;

        #region Properties

        [ObservableProperty]
        private bool _isConnected = false;

        [ObservableProperty]
        private string _lastErrorMessage = string.Empty;

        [ObservableProperty]
        private int _selectedChannel = 7; // 默认选中所有通道

        [ObservableProperty]
        private bool _isClearDialogOpen = false;

        public ObservableCollection<SensorChannelData> SensorChannels { get; }

        #endregion

        public DataDisplayViewModel(IModbusService? modbusService = null, ConfigViewModel? configViewModel = null)
        {
            _modbusService = modbusService;
            _configViewModel = configViewModel;

            SensorChannels = new ObservableCollection<SensorChannelData>
            {
                new SensorChannelData { ChannelName = "Fx", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress },
                new SensorChannelData { ChannelName = "Fy", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 2, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 2 },
                new SensorChannelData { ChannelName = "Fz", Unit = "N", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 4, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 4 },
                new SensorChannelData { ChannelName = "Mx", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 6, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 6 },
                new SensorChannelData { ChannelName = "My", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 8, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 8 },
                new SensorChannelData { ChannelName = "Mz", Unit = "N·m", LAddress = AppConstants.SensorRegisters.ForceDataStartAddress + 10, MvVLAddress = AppConstants.SensorRegisters.MvVDataStartAddress + 10 }
            };
        }

        #region Public Methods

        public void UpdateSensorChannels(double[] values, double[] mvvValues)
        {
            for (int i = 0; i < 6; i++)
            {
                SensorChannels[i].UpdateValues(values[i], mvvValues[i]);
            }
            LastErrorMessage = string.Empty;
        }

        public void SetError(string errorMessage)
        {
            LastErrorMessage = errorMessage;
        }

        #endregion

        #region Commands

        [RelayCommand]
        private void ShowClearDialog()
        {
            IsClearDialogOpen = true;
        }

        [RelayCommand]
        private void CancelClear()
        {
            IsClearDialogOpen = false;
        }

        [RelayCommand]
        private async Task ConfirmClearAsync()
        {
            if (_modbusService == null || !_modbusService.IsConnected)
            {
                SetError("设备未连接，无法清零");
                IsClearDialogOpen = false;
                return;
            }

            try
            {
                await _modbusService.ClearChannelAsync(SelectedChannel);
                string message = SelectedChannel == 7 ? "所有通道已清零" : $"通道 {SelectedChannel} 已清零";
                SetError(""); // 清除错误信息
                System.Diagnostics.Debug.WriteLine(message);
                IsClearDialogOpen = false;
            }
            catch (Exception ex)
            {
                SetError($"清零失败: {ex.Message}");
                IsClearDialogOpen = false;
            }
        }

        [RelayCommand]
        private void OpenDecouplingMatrix()
        {
            var viewModel = new DecouplingMatrixViewModel(_modbusService);
            var window = new DecouplingMatrixWindow(viewModel)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };
            window.ShowDialog();
        }

        [RelayCommand]
        private async Task RestoreFactoryDefaultsAsync()
        {
            if (_configViewModel != null)
            {
                await _configViewModel.RestoreFactoryDefaultsCommand.ExecuteAsync(null);
            }
        }

        #endregion
    }
}