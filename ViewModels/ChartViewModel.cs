using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ForceScope.Constants;
using ForceScope.Models;

namespace ForceScope.ViewModels
{
    public partial class ChartViewModel : ViewModelBase
    {
        private readonly double _timeWindowSeconds = AppConstants.DataAcquisition.DefaultTimeWindowSeconds;
        private readonly Queue<double> _forceXData = new();
        private readonly Queue<double> _forceYData = new();
        private readonly Queue<double> _forceZData = new();
        private readonly Queue<double> _torqueXData = new();
        private readonly Queue<double> _torqueYData = new();
        private readonly Queue<double> _torqueZData = new();
        private readonly Queue<double> _mvvXData = new();
        private readonly Queue<double> _mvvYData = new();
        private readonly Queue<double> _mvvZData = new();
        private readonly Queue<double> _mvvMxData = new();
        private readonly Queue<double> _mvvMyData = new();
        private readonly Queue<double> _mvvMzData = new();
        private readonly Queue<double> _timeStamps = new();
        private DateTime _startTime = DateTime.Now;

        private double[] _forceXArray = Array.Empty<double>();
        private double[] _forceYArray = Array.Empty<double>();
        private double[] _forceZArray = Array.Empty<double>();
        private double[] _torqueXArray = Array.Empty<double>();
        private double[] _torqueYArray = Array.Empty<double>();
        private double[] _torqueZArray = Array.Empty<double>();
        private double[] _mvvXArray = Array.Empty<double>();
        private double[] _mvvYArray = Array.Empty<double>();
        private double[] _mvvZArray = Array.Empty<double>();
        private double[] _mvvMxArray = Array.Empty<double>();
        private double[] _mvvMyArray = Array.Empty<double>();
        private double[] _mvvMzArray = Array.Empty<double>();
        private double[] _timeArray = Array.Empty<double>();
        private bool _arraysNeedUpdate = false;

        #region Properties

        [ObservableProperty]
        private bool _isConnected = false;

        public event EventHandler? ChartsUpdated;

        #endregion

        public ChartViewModel()
        {
        }

        #region Public Methods

        public void ResetChartData()
        {
            _forceXData.Clear();
            _forceYData.Clear();
            _forceZData.Clear();
            _torqueXData.Clear();
            _torqueYData.Clear();
            _torqueZData.Clear();
            _mvvXData.Clear();
            _mvvYData.Clear();
            _mvvZData.Clear();
            _mvvMxData.Clear();
            _mvvMyData.Clear();
            _mvvMzData.Clear();
            _timeStamps.Clear();
            _startTime = DateTime.Now;
        }

        public void UpdateChartData(ObservableCollection<SensorChannelData> sensorChannels)
        {
            double elapsedSeconds = (DateTime.Now - _startTime).TotalSeconds;
            _timeStamps.Enqueue(elapsedSeconds);

            _forceXData.Enqueue(sensorChannels[0].Value);
            _forceYData.Enqueue(sensorChannels[1].Value);
            _forceZData.Enqueue(sensorChannels[2].Value);

            _torqueXData.Enqueue(sensorChannels[3].Value);
            _torqueYData.Enqueue(sensorChannels[4].Value);
            _torqueZData.Enqueue(sensorChannels[5].Value);

            _mvvXData.Enqueue(sensorChannels[0].MvPerV);
            _mvvYData.Enqueue(sensorChannels[1].MvPerV);
            _mvvZData.Enqueue(sensorChannels[2].MvPerV);
            _mvvMxData.Enqueue(sensorChannels[3].MvPerV);
            _mvvMyData.Enqueue(sensorChannels[4].MvPerV);
            _mvvMzData.Enqueue(sensorChannels[5].MvPerV);

            double cutoffTime = elapsedSeconds - _timeWindowSeconds;
            while (_timeStamps.Count > 0 && _timeStamps.Peek() < cutoffTime)
            {
                _timeStamps.Dequeue();
                _forceXData.Dequeue();
                _forceYData.Dequeue();
                _forceZData.Dequeue();
                _torqueXData.Dequeue();
                _torqueYData.Dequeue();
                _torqueZData.Dequeue();
                _mvvXData.Dequeue();
                _mvvYData.Dequeue();
                _mvvZData.Dequeue();
                _mvvMxData.Dequeue();
                _mvvMyData.Dequeue();
                _mvvMzData.Dequeue();
            }

            _arraysNeedUpdate = true;

            ChartsUpdated?.Invoke(this, EventArgs.Empty);
        }

        public (double[] time, double[] fx, double[] fy, double[] fz) GetForceChartDataArrays()
        {
            if (_arraysNeedUpdate)
                UpdateCachedArrays();
            return (_timeArray, _forceXArray, _forceYArray, _forceZArray);
        }

        public (double[] time, double[] mx, double[] my, double[] mz) GetTorqueChartDataArrays()
        {
            if (_arraysNeedUpdate)
                UpdateCachedArrays();
            return (_timeArray, _torqueXArray, _torqueYArray, _torqueZArray);
        }

        public (double[] time, double[] fx, double[] fy, double[] fz, double[] mx, double[] my, double[] mz) GetMvVChartDataArrays()
        {
            if (_arraysNeedUpdate)
                UpdateCachedArrays();
            return (_timeArray, _mvvXArray, _mvvYArray, _mvvZArray, _mvvMxArray, _mvvMyArray, _mvvMzArray);
        }

        #endregion

        #region Private Methods

        private void UpdateCachedArrays()
        {
            int count = _timeStamps.Count;

            if (_timeArray.Length != count)
            {
                _timeArray = new double[count];
                _forceXArray = new double[count];
                _forceYArray = new double[count];
                _forceZArray = new double[count];
                _torqueXArray = new double[count];
                _torqueYArray = new double[count];
                _torqueZArray = new double[count];
                _mvvXArray = new double[count];
                _mvvYArray = new double[count];
                _mvvZArray = new double[count];
                _mvvMxArray = new double[count];
                _mvvMyArray = new double[count];
                _mvvMzArray = new double[count];
            }

            _timeStamps.CopyTo(_timeArray, 0);
            _forceXData.CopyTo(_forceXArray, 0);
            _forceYData.CopyTo(_forceYArray, 0);
            _forceZData.CopyTo(_forceZArray, 0);
            _torqueXData.CopyTo(_torqueXArray, 0);
            _torqueYData.CopyTo(_torqueYArray, 0);
            _torqueZData.CopyTo(_torqueZArray, 0);
            _mvvXData.CopyTo(_mvvXArray, 0);
            _mvvYData.CopyTo(_mvvYArray, 0);
            _mvvZData.CopyTo(_mvvZArray, 0);
            _mvvMxData.CopyTo(_mvvMxArray, 0);
            _mvvMyData.CopyTo(_mvvMyArray, 0);
            _mvvMzData.CopyTo(_mvvMzArray, 0);

            _arraysNeedUpdate = false;
        }

        #endregion
    }
}