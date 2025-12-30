using System.Collections.ObjectModel;
using System.IO.Ports;
using System.Windows;
using System.Windows.Input;
using ForceScope.Commands;
using ForceScope.Models;
using ForceScope.Services;

namespace ForceScope.ViewModels
{
    /// <summary>
    /// 主窗口ViewModel
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        private readonly IModbusService _modbusService;

        #region Properties

        private string _selectedPort = "COM1";
        public string SelectedPort
        {
            get => _selectedPort;
            set => SetProperty(ref _selectedPort, value);
        }

        private int _selectedBaudRate = 9600;
        public int SelectedBaudRate
        {
            get => _selectedBaudRate;
            set => SetProperty(ref _selectedBaudRate, value);
        }

        private int _selectedDataBits = 8;
        public int SelectedDataBits
        {
            get => _selectedDataBits;
            set => SetProperty(ref _selectedDataBits, value);
        }

        private StopBits _selectedStopBits = StopBits.One;
        public StopBits SelectedStopBits
        {
            get => _selectedStopBits;
            set => SetProperty(ref _selectedStopBits, value);
        }

        private Parity _selectedParity = Parity.None;
        public Parity SelectedParity
        {
            get => _selectedParity;
            set => SetProperty(ref _selectedParity, value);
        }

        private byte _slaveAddress = 1;
        public byte SlaveAddress
        {
            get => _slaveAddress;
            set => SetProperty(ref _slaveAddress, value);
        }

        private ConnectionStatus _connectionStatus = ConnectionStatus.Disconnected;
        public ConnectionStatus ConnectionStatus
        {
            get => _connectionStatus;
            set
            {
                if (SetProperty(ref _connectionStatus, value))
                {
                    OnPropertyChanged(nameof(ConnectionStatusText));
                    OnPropertyChanged(nameof(IsConnected));
                    OnPropertyChanged(nameof(IsDisconnected));
                }
            }
        }

        public string ConnectionStatusText => ConnectionStatus switch
        {
            ConnectionStatus.Disconnected => "未连接",
            ConnectionStatus.Connecting => "连接中...",
            ConnectionStatus.Connected => "已连接",
            ConnectionStatus.Error => "连接错误",
            _ => "未知状态"
        };

        public bool IsConnected => ConnectionStatus == ConnectionStatus.Connected;
        public bool IsDisconnected => ConnectionStatus == ConnectionStatus.Disconnected;

        public ObservableCollection<string> AvailablePorts { get; }
        public ObservableCollection<int> BaudRates { get; }
        public ObservableCollection<int> DataBitsList { get; }
        public ObservableCollection<StopBits> StopBitsList { get; }
        public ObservableCollection<Parity> ParityList { get; }

        #endregion

        #region Commands

        public ICommand ConnectCommand { get; }
        public ICommand DisconnectCommand { get; }
        public ICommand RefreshPortsCommand { get; }

        #endregion

        public MainViewModel()
        {
            _modbusService = new ModbusService();
            _modbusService.ConnectionStatusChanged += OnConnectionStatusChanged;

            // 初始化可用选项
            AvailablePorts = new ObservableCollection<string>();
            BaudRates = new ObservableCollection<int> { 2400, 4800, 9600, 19200, 38400, 57600, 115200 };
            DataBitsList = new ObservableCollection<int> { 5, 6, 7, 8 };
            StopBitsList = new ObservableCollection<StopBits> 
            { 
                StopBits.One, 
                StopBits.OnePointFive, 
                StopBits.Two 
            };
            ParityList = new ObservableCollection<Parity> 
            { 
                Parity.None, 
                Parity.Odd, 
                Parity.Even, 
                Parity.Mark, 
                Parity.Space 
            };

            // 初始化命令
            ConnectCommand = new RelayCommand(
                async _ => await ConnectAsync(),
                _ => ConnectionStatus == ConnectionStatus.Disconnected);

            DisconnectCommand = new RelayCommand(
                async _ => await DisconnectAsync(),
                _ => ConnectionStatus == ConnectionStatus.Connected);

            RefreshPortsCommand = new RelayCommand(_ => RefreshPorts());

            // 刷新串口列表
            RefreshPorts();
        }

        private void RefreshPorts()
        {
            AvailablePorts.Clear();
            var ports = SerialPort.GetPortNames();
            foreach (var port in ports)
            {
                AvailablePorts.Add(port);
            }

            if (AvailablePorts.Count > 0 && !AvailablePorts.Contains(SelectedPort))
            {
                SelectedPort = AvailablePorts[0];
            }
        }

        private async Task ConnectAsync()
        {
            try
            {
                var config = new SerialPortConfig
                {
                    PortName = SelectedPort,
                    BaudRate = SelectedBaudRate,
                    DataBits = SelectedDataBits,
                    StopBits = SelectedStopBits,
                    Parity = SelectedParity,
                    SlaveAddress = SlaveAddress
                };

                var result = await _modbusService.ConnectAsync(config);
                if (!result)
                {
                    MessageBox.Show("连接失败，请检查串口参数和设备连接状态。", "连接错误", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"连接异常: {ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task DisconnectAsync()
        {
            try
            {
                await _modbusService.DisconnectAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"断开连接异常: {ex.Message}", "错误", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnConnectionStatusChanged(object? sender, ConnectionStatus status)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                ConnectionStatus = status;
            });
        }
    }
}
