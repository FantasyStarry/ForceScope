using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ForceScope.Controls
{
    /// <summary>
    /// 实时曲线图控件
    /// </summary>
    public partial class RealtimeChart : UserControl
    {
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(RealtimeChart),
                new PropertyMetadata("实时曲线", OnTitleChanged));

        public static readonly DependencyProperty XLabelProperty =
            DependencyProperty.Register(nameof(XLabel), typeof(string), typeof(RealtimeChart),
                new PropertyMetadata("时间 (s)"));

        public static readonly DependencyProperty YLabelProperty =
            DependencyProperty.Register(nameof(YLabel), typeof(string), typeof(RealtimeChart),
                new PropertyMetadata("数值"));

        private const int MARGIN_LEFT = 60;
        private const int MARGIN_RIGHT = 20;
        private const int MARGIN_TOP = 20;
        private const int MARGIN_BOTTOM = 40;
        private const int GRID_LINE_COUNT = 5;

        private readonly List<ChartSeries> _series = new();
        private double _minX, _maxX, _minY, _maxY;

        public RealtimeChart()
        {
            InitializeComponent();
            SizeChanged += OnSizeChanged;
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
            if (d is RealtimeChart chart)
            {
                chart.TitleTextBlock.Text = e.NewValue as string;
            }
        }

        /// <summary>
        /// 添加数据系列
        /// </summary>
        public void AddSeries(string name, Color color, double lineWidth = 2)
        {
            var series = new ChartSeries
            {
                Name = name,
                Color = color,
                LineWidth = lineWidth,
                XData = new List<double>(),
                YData = new List<double>()
            };
            _series.Add(series);
            UpdateLegend();
        }

        /// <summary>
        /// 清除所有系列
        /// </summary>
        public void ClearSeries()
        {
            _series.Clear();
            DataCanvas.Children.Clear();
            UpdateLegend();
        }

        /// <summary>
        /// 更新图表数据
        /// </summary>
        public void UpdateData(List<(double x, double y)>[] seriesData)
        {
            if (seriesData == null || seriesData.Length != _series.Count)
                return;

            // 更新数据
            for (int i = 0; i < _series.Count; i++)
            {
                _series[i].XData = seriesData[i].Select(p => p.x).ToList();
                _series[i].YData = seriesData[i].Select(p => p.y).ToList();
            }

            // 计算数据范围
            CalculateDataRange();

            // 重绘图表
            Render();
        }

        /// <summary>
        /// 便捷方法：更新单系列数据
        /// </summary>
        public void UpdateData(double[] xData, double[] yData, int seriesIndex = 0)
        {
            if (seriesIndex >= _series.Count || xData == null || yData == null)
                return;

            _series[seriesIndex].XData = xData.ToList();
            _series[seriesIndex].YData = yData.ToList();

            CalculateDataRange();
            Render();
        }

        private void CalculateDataRange()
        {
            if (_series.Count == 0 || _series.All(s => s.XData.Count == 0))
            {
                _minX = 0; _maxX = 10;
                _minY = -1; _maxY = 1;
                return;
            }

            _minX = _series.SelectMany(s => s.XData).Min();
            _maxX = _series.SelectMany(s => s.XData).Max();
            _minY = _series.SelectMany(s => s.YData).Min();
            _maxY = _series.SelectMany(s => s.YData).Max();

            // 添加边距
            double xRange = _maxX - _minX;
            double yRange = _maxY - _minY;

            if (xRange < 0.01) xRange = 1;
            if (yRange < 0.01) yRange = 1;

            _minX -= xRange * 0.05;
            _maxX += xRange * 0.05;
            _minY -= yRange * 0.1;
            _maxY += yRange * 0.1;
        }

        private void Render()
        {
            if (ActualWidth < 10 || ActualHeight < 10)
                return;

            DrawGrid();
            DrawAxes();
            DrawData();
        }

        private void DrawGrid()
        {
            GridCanvas.Children.Clear();

            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;

            // 绘制横向网格线
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double y = MARGIN_TOP + (chartHeight * i / GRID_LINE_COUNT);
                var line = new Line
                {
                    X1 = MARGIN_LEFT,
                    Y1 = y,
                    X2 = MARGIN_LEFT + chartWidth,
                    Y2 = y,
                    Stroke = new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D)),
                    StrokeThickness = 1
                };
                GridCanvas.Children.Add(line);
            }

            // 绘制纵向网格线
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double x = MARGIN_LEFT + (chartWidth * i / GRID_LINE_COUNT);
                var line = new Line
                {
                    X1 = x,
                    Y1 = MARGIN_TOP,
                    X2 = x,
                    Y2 = MARGIN_TOP + chartHeight,
                    Stroke = new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D)),
                    StrokeThickness = 1
                };
                GridCanvas.Children.Add(line);
            }
        }

        private void DrawAxes()
        {
            AxisCanvas.Children.Clear();

            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;

            var axisColor = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E));
            var textColor = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E));

            // Y轴刻度和标签
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double y = MARGIN_TOP + (chartHeight * i / GRID_LINE_COUNT);
                double value = _maxY - ((_maxY - _minY) * i / GRID_LINE_COUNT);

                var label = new TextBlock
                {
                    Text = ((int)Math.Round(value)).ToString(),
                    Foreground = textColor,
                    FontSize = 10,
                    TextAlignment = TextAlignment.Right,
                    Width = MARGIN_LEFT - 10
                };
                Canvas.SetLeft(label, 0);
                Canvas.SetTop(label, y - 7);
                AxisCanvas.Children.Add(label);
            }

            // X轴刻度和标签
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double x = MARGIN_LEFT + (chartWidth * i / GRID_LINE_COUNT);
                double value = _minX + ((_maxX - _minX) * i / GRID_LINE_COUNT);

                var label = new TextBlock
                {
                    Text = value.ToString("F1"),
                    Foreground = textColor,
                    FontSize = 10,
                    TextAlignment = TextAlignment.Center,
                    Width = 60
                };
                Canvas.SetLeft(label, x - 30);
                Canvas.SetTop(label, MARGIN_TOP + chartHeight + 5);
                AxisCanvas.Children.Add(label);
            }

            // X轴标签
            var xLabel = new TextBlock
            {
                Text = XLabel,
                Foreground = textColor,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
            Canvas.SetLeft(xLabel, MARGIN_LEFT + chartWidth / 2 - 30);
            Canvas.SetTop(xLabel, ActualHeight - 20);
            AxisCanvas.Children.Add(xLabel);

            // Y轴标签
            var yLabel = new TextBlock
            {
                Text = YLabel,
                Foreground = textColor,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                RenderTransform = new RotateTransform(-90)
            };
            Canvas.SetLeft(yLabel, 15);
            Canvas.SetTop(yLabel, MARGIN_TOP + chartHeight / 2 + 30);
            AxisCanvas.Children.Add(yLabel);
        }

        private void DrawData()
        {
            DataCanvas.Children.Clear();

            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;

            foreach (var series in _series)
            {
                if (series.XData.Count < 2)
                    continue;

                var polyline = new Polyline
                {
                    Stroke = new SolidColorBrush(series.Color),
                    StrokeThickness = series.LineWidth,
                    Points = new PointCollection()
                };

                for (int i = 0; i < series.XData.Count; i++)
                {
                    double x = MARGIN_LEFT + ((series.XData[i] - _minX) / (_maxX - _minX)) * chartWidth;
                    double y = MARGIN_TOP + chartHeight - ((series.YData[i] - _minY) / (_maxY - _minY)) * chartHeight;
                    polyline.Points.Add(new Point(x, y));
                }

                DataCanvas.Children.Add(polyline);
            }
        }

        private void UpdateLegend()
        {
            LegendPanel.Children.Clear();

            foreach (var series in _series)
            {
                var legendItem = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(5, 2, 5, 2)
                };

                var colorRect = new Rectangle
                {
                    Width = 20,
                    Height = 3,
                    Fill = new SolidColorBrush(series.Color),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                };

                var nameText = new TextBlock
                {
                    Text = series.Name,
                    Foreground = new SolidColorBrush(Color.FromRgb(0xE6, 0xED, 0xF3)),
                    FontSize = 11,
                    VerticalAlignment = VerticalAlignment.Center
                };

                legendItem.Children.Add(colorRect);
                legendItem.Children.Add(nameText);
                LegendPanel.Children.Add(legendItem);
            }
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            Render();
        }

        private class ChartSeries
        {
            public string Name { get; set; } = string.Empty;
            public Color Color { get; set; }
            public double LineWidth { get; set; }
            public List<double> XData { get; set; } = new();
            public List<double> YData { get; set; } = new();
        }
    }
}
