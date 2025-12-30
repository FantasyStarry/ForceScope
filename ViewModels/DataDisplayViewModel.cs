using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ForceScope.Constants;
using ForceScope.Models;

namespace ForceScope.ViewModels
{
    public partial class DataDisplayViewModel : ViewModelBase
    {
        #region Properties

        [ObservableProperty]
        private bool _isConnected = false;

        [ObservableProperty]
        private string _lastErrorMessage = string.Empty;

        public ObservableCollection<SensorChannelData> SensorChannels { get; }

        #endregion

        public DataDisplayViewModel()
        {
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
    }
}