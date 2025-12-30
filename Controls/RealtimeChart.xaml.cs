using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ForceScope.Controls
{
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
        
        // 缓存的UI元素，避免重复创建
        private readonly List<Line> _gridLinesH = new();
        private readonly List<Line> _gridLinesV = new();
        private readonly List<TextBlock> _yLabels = new();
        private readonly List<TextBlock> _xLabels = new();
        private TextBlock? _xAxisLabel;
        private TextBlock? _yAxisLabel;
        private readonly List<Polyline> _dataPolylines = new();
        private bool _gridInitialized = false;
        
        // 缓存画刷
        private static readonly SolidColorBrush GridBrush = new(Color.FromRgb(0x30, 0x36, 0x3D));
        private static readonly SolidColorBrush TextBrush = new(Color.FromRgb(0x8B, 0x94, 0x9E));
        private static readonly SolidColorBrush LegendTextBrush = new(Color.FromRgb(0xE6, 0xED, 0xF3));
        
        static RealtimeChart()
        {
            GridBrush.Freeze();
            TextBrush.Freeze();
            LegendTextBrush.Freeze();
        }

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

        public void AddSeries(string name, Color color, double lineWidth = 2)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            
            var series = new ChartSeries
            {
                Name = name,
                Color = color,
                Brush = brush,
                LineWidth = lineWidth,
                XData = Array.Empty<double>(),
                YData = Array.Empty<double>()
            };
            _series.Add(series);
            
            // 预创建Polyline
            var polyline = new Polyline
            {
                Stroke = brush,
                StrokeThickness = lineWidth,
                Points = new PointCollection(),
                StrokeLineJoin = PenLineJoin.Round, // 优化线条连接，减少锯齿
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
            
            // 启用硬件加速提示
            RenderOptions.SetEdgeMode(polyline, EdgeMode.Aliased);
            
            _dataPolylines.Add(polyline);
            DataCanvas.Children.Add(polyline);
            
            UpdateLegend();
        }

        public void ClearSeries()
        {
            _series.Clear();
            _dataPolylines.Clear();
            DataCanvas.Children.Clear();
            UpdateLegend();
        }

        public void UpdateDataArrays(double[] xData, double[][] yDataArrays)
        {
            if (yDataArrays == null || yDataArrays.Length != _series.Count || xData == null)
                return;

            // 批量更新引用
            for (int i = 0; i < _series.Count; i++)
            {
                _series[i].XData = xData;
                _series[i].YData = yDataArrays[i];
            }

            CalculateDataRange();
            Render();
        }

        public void UpdateData(List<(double x, double y)>[] seriesData)
        {
            if (seriesData == null || seriesData.Length != _series.Count)
                return;

            for (int i = 0; i < _series.Count; i++)
            {
                _series[i].XData = seriesData[i].Select(p => p.x).ToArray();
                _series[i].YData = seriesData[i].Select(p => p.y).ToArray();
            }

            CalculateDataRange();
            Render();
        }

        public void UpdateData(double[] xData, double[] yData, int seriesIndex = 0)
        {
            if (seriesIndex >= _series.Count || xData == null || yData == null)
                return;

            _series[seriesIndex].XData = xData;
            _series[seriesIndex].YData = yData;

            CalculateDataRange();
            Render();
        }

        private void CalculateDataRange()
        {
            if (_series.Count == 0 || _series.All(s => s.XData.Length == 0))
            {
                _minX = 0; _maxX = 10;
                _minY = -1; _maxY = 1;
                return;
            }

            _minX = double.MaxValue;
            _maxX = double.MinValue;
            _minY = double.MaxValue;
            _maxY = double.MinValue;
            
            foreach (var s in _series)
            {
                if (s.XData.Length == 0) continue;
                
                var xData = s.XData;
                var yData = s.YData;
                
                for (int i = 0; i < xData.Length; i++)
                {
                    double xVal = xData[i];
                    if (xVal < _minX) _minX = xVal;
                    if (xVal > _maxX) _maxX = xVal;
                }
                for (int i = 0; i < yData.Length; i++)
                {
                    double yVal = yData[i];
                    if (yVal < _minY) _minY = yVal;
                    if (yVal > _maxY) _maxY = yVal;
                }
            }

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

            EnsureGridInitialized();
            UpdateGrid();
            UpdateAxes();
            UpdateDataLines();
        }

        private void EnsureGridInitialized()
        {
            if (_gridInitialized) return;
            
            // 创建横向网格线
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                var line = new Line { Stroke = GridBrush, StrokeThickness = 1 };
                _gridLinesH.Add(line);
                GridCanvas.Children.Add(line);
            }
            
            // 创建纵向网格线
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                var line = new Line { Stroke = GridBrush, StrokeThickness = 1 };
                _gridLinesV.Add(line);
                GridCanvas.Children.Add(line);
            }
            
            // 创建Y轴标签
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                var label = new TextBlock
                {
                    Foreground = TextBrush,
                    FontSize = 10,
                    TextAlignment = TextAlignment.Right,
                    Width = MARGIN_LEFT - 10
                };
                _yLabels.Add(label);
                AxisCanvas.Children.Add(label);
            }
            
            // 创建X轴标签
            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                var label = new TextBlock
                {
                    Foreground = TextBrush,
                    FontSize = 10,
                    TextAlignment = TextAlignment.Center,
                    Width = 60
                };
                _xLabels.Add(label);
                AxisCanvas.Children.Add(label);
            }
            
            // 创建轴标签
            _xAxisLabel = new TextBlock
            {
                Text = XLabel,
                Foreground = TextBrush,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
            AxisCanvas.Children.Add(_xAxisLabel);
            
            _yAxisLabel = new TextBlock
            {
                Text = YLabel,
                Foreground = TextBrush,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                RenderTransform = new RotateTransform(-90)
            };
            AxisCanvas.Children.Add(_yAxisLabel);
            
            _gridInitialized = true;
        }

        private void UpdateGrid()
        {
            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;

            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double y = MARGIN_TOP + (chartHeight * i / GRID_LINE_COUNT);
                _gridLinesH[i].X1 = MARGIN_LEFT;
                _gridLinesH[i].Y1 = y;
                _gridLinesH[i].X2 = MARGIN_LEFT + chartWidth;
                _gridLinesH[i].Y2 = y;
            }

            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double x = MARGIN_LEFT + (chartWidth * i / GRID_LINE_COUNT);
                _gridLinesV[i].X1 = x;
                _gridLinesV[i].Y1 = MARGIN_TOP;
                _gridLinesV[i].X2 = x;
                _gridLinesV[i].Y2 = MARGIN_TOP + chartHeight;
            }
        }

        private void UpdateAxes()
        {
            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;

            double yStep = (_maxY - _minY) / GRID_LINE_COUNT;
            double xStep = (_maxX - _minX) / GRID_LINE_COUNT;

            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double y = MARGIN_TOP + (chartHeight * i / GRID_LINE_COUNT);
                double value = _maxY - (yStep * i);
                
                _yLabels[i].Text = ((int)Math.Round(value)).ToString();
                Canvas.SetLeft(_yLabels[i], 0);
                Canvas.SetTop(_yLabels[i], y - 7);
            }

            for (int i = 0; i <= GRID_LINE_COUNT; i++)
            {
                double x = MARGIN_LEFT + (chartWidth * i / GRID_LINE_COUNT);
                double value = _minX + (xStep * i);
                
                _xLabels[i].Text = value.ToString("F1");
                Canvas.SetLeft(_xLabels[i], x - 30);
                Canvas.SetTop(_xLabels[i], MARGIN_TOP + chartHeight + 5);
            }

            if (_xAxisLabel != null)
            {
                _xAxisLabel.Text = XLabel;
                Canvas.SetLeft(_xAxisLabel, MARGIN_LEFT + chartWidth / 2 - 30);
                Canvas.SetTop(_xAxisLabel, ActualHeight - 20);
            }

            if (_yAxisLabel != null)
            {
                _yAxisLabel.Text = YLabel;
                Canvas.SetLeft(_yAxisLabel, 15);
                Canvas.SetTop(_yAxisLabel, MARGIN_TOP + chartHeight / 2 + 30);
            }
        }

        private void UpdateDataLines()
        {
            double chartWidth = ActualWidth - MARGIN_LEFT - MARGIN_RIGHT;
            double chartHeight = ActualHeight - MARGIN_TOP - MARGIN_BOTTOM;
            double xRange = _maxX - _minX;
            double yRange = _maxY - _minY;
            
            double xScale = chartWidth / xRange;
            double yScale = chartHeight / yRange;

            for (int s = 0; s < _series.Count && s < _dataPolylines.Count; s++)
            {
                var series = _series[s];
                var polyline = _dataPolylines[s];
                
                if (series.XData.Length < 2)
                {
                    polyline.Points.Clear();
                    continue;
                }

                var points = polyline.Points;
                int dataCount = series.XData.Length;
                
                // 如果点数变化，调整集合大小
                while (points.Count > dataCount)
                    points.RemoveAt(points.Count - 1);
                while (points.Count < dataCount)
                    points.Add(new Point());

                // 优化：直接更新点坐标
                var xData = series.XData;
                var yData = series.YData;
                
                for (int i = 0; i < dataCount; i++)
                {
                    double x = MARGIN_LEFT + ((xData[i] - _minX) * xScale);
                    double y = MARGIN_TOP + chartHeight - ((yData[i] - _minY) * yScale);
                    points[i] = new Point(x, y);
                }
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
                    Fill = series.Brush,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 5, 0)
                };

                var nameText = new TextBlock
                {
                    Text = series.Name,
                    Foreground = LegendTextBrush,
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
            public SolidColorBrush Brush { get; set; } = null!;
            public double LineWidth { get; set; }
            public double[] XData { get; set; } = Array.Empty<double>();
            public double[] YData { get; set; } = Array.Empty<double>();
        }
    }
}