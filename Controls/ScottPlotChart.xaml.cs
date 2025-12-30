using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScottPlot;
using ScottPlot.Plottables;
using ScottPlot.DataSources;

namespace ForceScope.Controls
{
    public partial class ScottPlotChart : UserControl
    {
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(ScottPlotChart),
                new PropertyMetadata("实时曲线", OnTitleChanged));

        public static readonly DependencyProperty XLabelProperty =
            DependencyProperty.Register(nameof(XLabel), typeof(string), typeof(ScottPlotChart),
                new PropertyMetadata("时间 (s)", OnXLabelChanged));

        public static readonly DependencyProperty YLabelProperty =
            DependencyProperty.Register(nameof(YLabel), typeof(string), typeof(ScottPlotChart),
                new PropertyMetadata("数值", OnYLabelChanged));

        private readonly Dictionary<string, Scatter> _linePlots = new();
        private readonly Dictionary<string, List<Coordinates>> _dataLists = new();

        public ScottPlotChart()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public string XLabel
        {
            get => (string)GetValue(XLabelProperty);
            set => SetValue(XLabelProperty, value);
        }

        public string YLabel
        {
            get => (string)GetValue(YLabelProperty);
            set => SetValue(YLabelProperty, value);
        }

        private static void OnTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScottPlotChart chart)
            {
                chart.TitleTextBlock.Text = e.NewValue as string ?? "";
            }
        }

        private static void OnXLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScottPlotChart chart && chart.IsLoaded)
            {
                chart.WpfPlot.Plot.Axes.Bottom.Label.Text = e.NewValue as string ?? "";
                chart.WpfPlot.Refresh();
            }
        }

        private static void OnYLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ScottPlotChart chart && chart.IsLoaded)
            {
                chart.WpfPlot.Plot.Axes.Left.Label.Text = e.NewValue as string ?? "";
                chart.WpfPlot.Refresh();
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            InitializeChart();
        }

        private void InitializeChart()
        {
            var plot = WpfPlot.Plot;

            plot.FigureBackground.Color = ScottPlot.Color.FromHex("#0D1117");
            plot.DataBackground.Color = ScottPlot.Color.FromHex("#161B22");

            plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#30363D");
            plot.Grid.MajorLineWidth = 1;

            plot.Axes.Color(ScottPlot.Color.FromHex("#8B949E"));

            plot.Axes.Bottom.Label.Text = XLabel;
            plot.Axes.Left.Label.Text = YLabel;
            plot.Axes.Bottom.Label.ForeColor = ScottPlot.Color.FromHex("#E6EDF3");
            plot.Axes.Left.Label.ForeColor = ScottPlot.Color.FromHex("#E6EDF3");

            plot.Axes.Margins(0.02, 0.1);

            plot.ShowLegend(Alignment.UpperRight);
            plot.Legend.BackgroundColor = ScottPlot.Color.FromHex("#33161B22");
            plot.Legend.FontColor = ScottPlot.Color.FromHex("#E6EDF3");
            plot.Legend.OutlineColor = ScottPlot.Color.FromHex("#30363D");

            WpfPlot.UserInputProcessor.IsEnabled = false;
        }

        public void AddSeries(string name, System.Windows.Media.Color color, double lineWidth = 2)
        {
            var scottColor = ScottPlot.Color.FromColor(System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B));
            
            var dataList = new List<Coordinates>();
            var scatter = WpfPlot.Plot.Add.Scatter(dataList);
            scatter.Color = scottColor;
            scatter.LineWidth = (float)lineWidth;
            scatter.LegendText = name;

            _linePlots[name] = scatter;
            _dataLists[name] = dataList;
        }

        public void UpdateDataArrays(double[] xData, double[][] yDataArrays)
        {
            if (xData == null || xData.Length == 0 || yDataArrays == null)
                return;

            var seriesNames = _linePlots.Keys.ToArray();
            
            for (int i = 0; i < Math.Min(seriesNames.Length, yDataArrays.Length); i++)
            {
                var seriesName = seriesNames[i];
                var yData = yDataArrays[i];

                if (yData != null && yData.Length > 0)
                {
                    var dataList = _dataLists[seriesName];
                    dataList.Clear();
                    
                    int minLength = Math.Min(xData.Length, yData.Length);
                    dataList.Capacity = Math.Max(dataList.Capacity, minLength);
                    
                    for (int j = 0; j < minLength; j++)
                    {
                        dataList.Add(new Coordinates(xData[j], yData[j]));
                    }
                }
            }

            WpfPlot.Plot.Axes.AutoScale();
            WpfPlot.Refresh();
        }

        public void Clear()
        {
            foreach (var dataList in _dataLists.Values)
            {
                dataList.Clear();
            }
            WpfPlot.Refresh();
        }
    }
}