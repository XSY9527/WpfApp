using System; // 引入基础类型，例如 Random、Math 和 DateTime。
using System.Collections.Generic; // 引入列表 List<T> 等集合类型。
using System.Globalization; // 引入不随电脑地区变化的数字和日期格式。
using System.IO; // 引入文件读写功能。
using System.Linq; // 引入集合查询扩展方法，例如 Count 和 ToList。
using System.Text; // 引入 UTF-8 编码等字符串工具。
using System.Windows; // 引入 WPF 窗口、Point 等基础类型。
using System.Windows.Controls; // 引入 Canvas、Button 等控件类型。
using System.Windows.Input; // 引入鼠标光标和鼠标事件类型。
using System.Windows.Media; // 引入颜色、画刷等图形类型。
using System.Windows.Media.Media3D; // 引入 Point3D 三维坐标类型。
using System.Windows.Shapes; // 引入 Line、Ellipse 和 Polygon 等图形。
using System.Windows.Threading; // 引入 DispatcherTimer 定时器。

namespace WpfApp // 声明当前代码所属的项目命名空间。
{ 
    /// <summary>
    /// 智能制造数据中心主窗口。
    /// </summary>
    /// <remarks>
    /// 窗口会定时刷新模拟生产数据，并绘制仪表盘、图表和三维工件。
    /// </remarks>
    public partial class MainWindow : Window
    { // 窗口类开始。
        private readonly Random _random = new Random(); // 创建随机数工具，用于生成模拟变化数据。
        private readonly DispatcherTimer _timer = new DispatcherTimer(); // 创建界面定时刷新计时器。
        private readonly List<double> _productionHistory = new List<double>(); // 保存 24 个生产趋势点。
        private readonly List<DeviceRow> _devices = new List<DeviceRow>(); // 保存每台设备的名称、状态和指标。
        private int _tick; // 保存定时器执行次数，作为数据变化的计数器。
        private double _modelYaw = 0.65; // 保存三维模型的左右旋转角度。
        private double _modelPitch = -0.5; // 保存三维模型的上下旋转角度。
        private double _modelZoom = 1.0; // 保存三维模型的缩放倍数。
        private bool _isDraggingModel; // 记录鼠标是否正在拖动三维模型。
        private Point _lastModelMousePosition; // 保存拖动前一次鼠标所在的位置。

        /// <summary>
        /// 初始化主窗口、控件事件、模拟数据和定时刷新。
        /// </summary>
        public MainWindow()
        { // 构造函数开始。
            InitializeComponent(); // 加载并创建 MainWindow.xaml 中定义的界面控件。
            Model3DCanvas.Background = new SolidColorBrush(Color.FromRgb(9, 21, 34)); // 设置三维画布背景为深蓝色。
            Model3DCanvas.Cursor = Cursors.Hand; // 鼠标移入画布时显示手形光标。
            Model3DCanvas.MouseLeftButtonDown += Model3DCanvas_MouseLeftButtonDown; // 注册左键按下事件。
            Model3DCanvas.MouseMove += Model3DCanvas_MouseMove; // 注册鼠标移动事件。
            Model3DCanvas.MouseLeftButtonUp += Model3DCanvas_MouseLeftButtonUp; // 注册左键松开事件。
            Model3DCanvas.LostMouseCapture += Model3DCanvas_LostMouseCapture; // 鼠标捕获意外丢失时结束拖动。
            Model3DCanvas.MouseWheel += Model3DCanvas_MouseWheel; // 注册滚轮缩放事件。
            InitializeMockData();
            Loaded += MainWindow_Loaded; // 界面加载完成后执行刷新逻辑。
            SizeChanged += MainWindow_SizeChanged; // 界面尺寸变化后重新绘制图表。
            Closed += MainWindow_Closed; // 窗口关闭时停止定时刷新。
            _timer.Interval = TimeSpan.FromSeconds(2); // 设置定时器每两秒触发一次。
            _timer.Tick += Timer_Tick;
            _timer.Start(); // 启动定时刷新。
        } // 构造函数结束。

        /// <summary>
        /// 界面首次加载完成时刷新仪表盘并绘制全部图表。
        /// </summary>
        /// <param name="sender">触发加载事件的对象。</param>
        /// <param name="e">加载事件数据。</param>
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        { // 加载事件处理方法开始。
            RefreshDashboard(); // 首次更新文字和设备表格。
            RedrawAllCharts(); // 首次绘制所有图形和模型。
        } // 加载事件处理方法结束。

        /// <summary>
        /// 界面尺寸改变时重新绘制全部图表。
        /// </summary>
        /// <param name="sender">触发尺寸变化事件的对象。</param>
        /// <param name="e">新的尺寸和尺寸变化数据。</param>
        private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
        { // 尺寸改变事件处理方法开始。
            if (IsLoaded) // 仅在界面已经加载完成时重新绘制。
                RedrawAllCharts(); // 根据新的画布尺寸重新绘制全部内容。
        } // 尺寸改变事件处理方法结束。

        /// <summary>
        /// 窗口关闭时停止定时刷新。
        /// </summary>
        /// <param name="sender">触发关闭事件的对象。</param>
        /// <param name="e">关闭事件数据。</param>
        private void MainWindow_Closed(object sender, EventArgs e)
        {
            _timer.Stop();
        }

        /// <summary>
        /// 初始化设备列表和生产趋势模拟数据。
        /// </summary>
        private void InitializeMockData()
        { // 模拟数据初始化方法开始。
            string[] names = { "CNC-01", "CNC-02", "ROB-01", "ASM-03", "LAS-02", "QC-01", "PKG-04", "CNC-05" }; // 定义设备编号数组。
            foreach (string name in names) // 遍历每一个设备编号。
            { // foreach 循环开始。
                _devices.Add(new DeviceRow // 创建设备数据对象并加入设备列表。
                { // 对象初始化开始。
                    Name = name, // 设置设备名称。
                    State = _random.Next(10) == 0 ? "待机" : "运行", // 随机设置初始状态，约十分之一为待机。
                    TemperatureValue = 35 + _random.NextDouble() * 28, // 随机生成 35 到 63 度之间的温度。
                    EfficiencyValue = 82 + _random.NextDouble() * 17 // 随机生成 82 到 99 的效率值。
                }); // 对象初始化和添加操作结束。
            } // foreach 循环结束。

            for (int i = 0; i < 24; i++) // 创建 24 个小时级或位置级的趋势数据。
                _productionHistory.Add(55 + 24 * Math.Sin((i - 5) * Math.PI / 12) + _random.NextDouble() * 12); // 用正弦曲线和随机数生成初始趋势值。
        } // 模拟数据初始化方法结束。

        /// <summary>
        /// 定时更新模拟生产指标、设备状态和所有图表。
        /// </summary>
        /// <param name="sender">触发定时器的对象。</param>
        /// <param name="e">定时器事件数据。</param>
        private void Timer_Tick(object sender, EventArgs e)
        { // 定时更新方法开始。
            _tick++; // 将计数器加 1。
            _productionHistory.RemoveAt(0); // 删除最旧的一条生产趋势数据。
            _productionHistory.Add(55 + 23 * Math.Sin((_tick + 18) * Math.PI / 12) + _random.NextDouble() * 14); // 在末尾添加新的趋势数据。

            foreach (DeviceRow device in _devices) // 遍历所有设备并更新指标。
            { // foreach 循环开始。
                device.TemperatureValue = Math.Max(32, Math.Min(72, device.TemperatureValue + (_random.NextDouble() - 0.48) * 2.4)); // 温度小幅变化，并限制在 32 到 72 度。
                device.EfficiencyValue = Math.Max(78, Math.Min(99.5, device.EfficiencyValue + (_random.NextDouble() - 0.47) * 0.8)); // 效率小幅变化，并限制在 78 到 99.5。
                if (_random.Next(30) == 0) // 每台设备约每 30 次有一次切换状态的机会。
                    device.State = device.State == "运行" ? "待机" : "运行"; // 在运行和待机之间切换状态。
            } // foreach 循环结束。

            OutputValue.Text = (8426 + _tick * _random.Next(2, 8)).ToString("N0", CultureInfo.InvariantCulture); // 更新累计产量并使用千位分隔格式。
            YieldValue.Text = (98.2 + _random.NextDouble() * 0.55).ToString("F2", CultureInfo.InvariantCulture) + "%"; // 更新良品率，保留两位小数。
            OeeValue.Text = (84.5 + _random.NextDouble() * 3.8).ToString("F1", CultureInfo.InvariantCulture) + "%"; // 更新设备综合效率，保留一位小数。
            OnlineValue.Text = (126 + _devices.Count(d => d.State == "运行")).ToString(CultureInfo.InvariantCulture); // 更新在线设备总数。
            RefreshDashboard(); // 重新刷新时钟和设备表格。
            RedrawAllCharts(); // 重新绘制所有图表和三维模型。
        } // 定时更新方法结束。

        /// <summary>
        /// 刷新当前时钟和设备状态表格。
        /// </summary>
        private void RefreshDashboard()
        { // 仪表盘刷新方法开始。
            ClockText.Text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture); // 显示当前时间，格式为时分秒。
            DeviceGrid.ItemsSource = null; // 先清除表格的数据来源，以便重新绑定。
            DeviceGrid.ItemsSource = _devices.ToList(); // 将设备列表复制后重新绑定到表格。 
        } // 仪表盘刷新方法结束。

        /// <summary>
        /// 重新绘制所有图表、二维路线和三维模型。
        /// </summary>
        private void RedrawAllCharts()
        { // 全部重绘方法开始。
            DrawLineChart(); // 绘制生产趋势折线图。
            DrawHeatmap(); // 绘制工位温度热力图。
            DrawBarChart(); // 绘制产量柱状图。 
            DrawPointCloud(); // 绘制二维点云效果。
            Draw2DPath(); // 绘制加工工艺二维路线。
            Draw3DModel(); // 绘制可旋转缩放的三维工件。
        } // 全部重绘方法结束。

        /// <summary>
        /// 绘制最近生产趋势折线图及刻度。
        /// </summary>
        private void DrawLineChart()
        { //折线图方法开始。
            Canvas canvas = LineChartCanvas; // 获取用于绘图的画布控件。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 画布太小时不绘制，避免除数或坐标异常。
            canvas.Children.Clear(); // 清除画布中上一次绘制的全部元素。
            double width = canvas.ActualWidth;
            double height = canvas.ActualHeight; // 读取画布当前高度。
            double left = 34, right = 10, top = 10, bottom = 22; // 设置图表四周的边距。
            double plotWidth = width - left - right; // 计算折线绘图区域的宽度。
            double plotHeight = height - top - bottom; // 计算折线绘图区域的高度。
            if (plotWidth <= 0 || plotHeight <= 0) return;

            for (int i = 0; i <= 4; i++) // 绘制五条水平刻度线。
            { // 刻度循环开始。
                double y = top + plotHeight * i / 4; // 按 0 到 100 百分比计算横线的纵坐标。
                AddLine(canvas, left, y, width - right, y, Color.FromRgb(25, 49, 66), 1); // 在画布上画一条水平刻度线。
                AddText(canvas, (100 - i * 20).ToString(CultureInfo.InvariantCulture), 0, y - 7, 27, 14, 9, Color.FromRgb(105, 137, 157), TextAlignment.Right); // 在左侧显示刻度数值。
            } // 刻度循环结束。

            for (int i = 0; i < 6; i++) // 绘制六个时间刻度。
                AddText(canvas, (i * 4).ToString("00", CultureInfo.InvariantCulture) + ":00", left + plotWidth * i / 5 - 16, height - 19, 38, 15, 9, Color.FromRgb(105, 137, 157), TextAlignment.Center); // 在底部显示 00:00 到 20:00。

            PointCollection points = new PointCollection(); // 创建折线的数据点集合。
            for (int i = 0; i < _productionHistory.Count; i++) // 遍历每一个历史生产值。
            { // 数据转换循环开始。
                double normalized = Math.Max(0, Math.Min(100, _productionHistory[i])); // 将数值限制在 0 到 100 的范围内。
                points.Add(new Point(left + plotWidth * i / (_productionHistory.Count - 1), top + plotHeight * (1 - normalized / 100))); // 将数值转换为画布上的坐标点。
            } // 数据转换循环结束。

            if (points.Count > 1) // 至少有两个点才可以画折线。
            { // 绘制折线块开始。
                System.Windows.Shapes.Polyline glow = new System.Windows.Shapes.Polyline { Points = points, Stroke = new SolidColorBrush(Color.FromArgb(45, 37, 207, 240)), StrokeThickness = 8, StrokeLineJoin = PenLineJoin.Round }; // 创建较粗的半透明发光线。
                canvas.Children.Add(glow); // 将发光线添加到画布。
                canvas.Children.Add(new System.Windows.Shapes.Polyline { Points = points, Stroke = new SolidColorBrush(Color.FromRgb(47, 211, 240)), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round }); // 在发光线上绘制明亮的细折线。
                Point last = points[points.Count - 1]; // 获取折线的最后一个点。
                AddEllipse(canvas, last.X - 4, last.Y - 4, 8, 8, Color.FromRgb(220, 251, 255), Color.FromRgb(45, 215, 241)); // 在折线末端绘制高亮圆点。
            } // 绘制折线块结束。
        } //折线图方法结束。

        /// <summary>
        /// 绘制工位温度热力图。
        /// </summary>
        private void DrawHeatmap()
        { // 热力图方法开始。
            Canvas canvas = HeatmapCanvas; // 获取热力图画布。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 尺寸不足时停止绘制。
            canvas.Children.Clear(); // 清除上一次绘制的热力格子。
            int columns = 8, rows = 5; // 热力图共有 8 列、5 行。
            double gap = 5; // 设置格子之间的间隔。
            double cellWidth = Math.Max(1, (canvas.ActualWidth - gap * (columns - 1) - 8) / columns); // 计算并限制格子的最小宽度。
            double cellHeight = Math.Max(1, (canvas.ActualHeight - gap * (rows - 1) - 22) / rows); // 计算并限制格子的最小高度。
            for (int row = 0; row < rows; row++) // 遍历每一行。
            { // 行循环开始。
                for (int column = 0; column < columns; column++) // 遍历这一行中的每一列。
                { // 列循环开始。
                    double value = 42 + 23 * Math.Abs(Math.Sin((row + 1) * 0.77 + column * 0.61 + _tick * 0.08)) + _random.NextDouble() * 5; // 计算随位置和时间变化的温度。
                    double x = 4 + column * (cellWidth + gap); // 计算格子的横坐标。
                    double y = 4 + row * (cellHeight + gap); // 计算格子的纵坐标。
                    Color color = HeatColor((value - 40) / 35); // 根据温度换算格子的渐变颜色。
                    Border cell = new Border { Width = cellWidth, Height = cellHeight, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(color), BorderBrush = new SolidColorBrush(Color.FromArgb(100, 145, 210, 230)), BorderThickness = new Thickness(1), Child = new TextBlock { Text = value.ToString("F0", CultureInfo.InvariantCulture), Foreground = Brushes.White, FontSize = 10, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; // 创建带温度文字的圆角格子。
                    cell.ToolTip = "工位 " + (row * columns + column + 1).ToString(CultureInfo.InvariantCulture) + " · " + value.ToString("F1", CultureInfo.InvariantCulture) + " °C"; // 鼠标悬停时显示工位号和精确温度。
                    Canvas.SetLeft(cell, x); // 设置格子的左边位置。
                    Canvas.SetTop(cell, y); // 设置格子的顶部位置。
                    canvas.Children.Add(cell); // 将格子添加到画布。
                } // 列循环结束。
            } // 行循环结束。
            string[] labels = { "1号线", "2号线", "3号线", "4号线", "5号线", "6号线", "7号线", "8号线" }; // 定义八条生产线的名称，与热力图的八列一一对应。
            for (int i = 0; i < labels.Length; i++) // 遍历生产线名称。
                AddText(canvas, labels[i], 4 + i * (cellWidth + gap), canvas.ActualHeight - 15, cellWidth, 14, 8, Color.FromRgb(111, 145, 164), TextAlignment.Center); // 在热力图底部显示每条生产线名称。
        } // 热力图方法结束。

        /// <summary>
        /// 绘制班组产量柱状图。
        /// </summary>
        private void DrawBarChart()
        { // 柱状图方法开始。
            Canvas canvas = BarChartCanvas; // 获取柱状图画布。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 尺寸不足时停止绘制。
            canvas.Children.Clear(); // 清除上一次绘制的柱子和文字。
            string[] labels = { "一组", "二组", "三组", "四组", "五组" }; // 定义五个班组名称。
            double[] values = { 1780, 2240, 1960, 2380, 1630 }; 
            double left = 8, right = 8, top = 15, bottom = 24; // 设置柱状图边距。
            double plotHeight = canvas.ActualHeight - top - bottom; // 计算柱状图可绘制的高度。
            double slot = (canvas.ActualWidth - left - right) / values.Length; // 计算每个柱子占用的横向位置。
            if (plotHeight <= 0 || slot <= 0) return;
            for (int i = 0; i <= 4; i++) // 绘制四条水平参考线。
            { // 水平线循环开始。
                double y = top + plotHeight * i / 4; // 按比例计算参考线纵坐标。
                AddLine(canvas, left, y, canvas.ActualWidth - right, y, Color.FromRgb(25, 49, 66), 1); // 添加一条参考线。
            } // 水平线循环结束。
            for (int i = 0; i < values.Length; i++) // 遍历每个班组的产量。
            { // 柱子循环开始。
                double barHeight = plotHeight * values[i] / 2600; // 将产量按最大值 2600 缩放为柱子高度。
                double x = left + slot * i + slot * 0.25; // 计算柱子左侧位置，使柱子居中于格子。
                Rectangle bar = new Rectangle { Width = slot * 0.5, Height = barHeight, RadiusX = 4, RadiusY = 4, Fill = new LinearGradientBrush(Color.FromRgb(39, 203, 229), Color.FromRgb(24, 105, 151), 90) }; // 创建带圆角和渐变的柱子。
                bar.ToolTip = labels[i] + " · " + values[i].ToString("N0", CultureInfo.InvariantCulture) + " 件"; // 鼠标悬停时显示班组和产量。
                Canvas.SetLeft(bar, x); // 设置柱子的横坐标。
                Canvas.SetTop(bar, top + plotHeight - barHeight); // 设置柱子的顶部，使柱子底部对齐。
                canvas.Children.Add(bar); // 将柱子添加到画布。
                AddText(canvas, values[i].ToString("N0", CultureInfo.InvariantCulture), x - 8, top + plotHeight - barHeight - 17, slot + 16, 15, 9, Color.FromRgb(131, 215, 232), TextAlignment.Center); // 在柱子上方显示产量。
                AddText(canvas, labels[i], left + slot * i, canvas.ActualHeight - 20, slot, 15, 9, Color.FromRgb(110, 142, 160), TextAlignment.Center); // 在底部显示班组名称。
            } // 柱子循环结束。
        } // 柱状图方法结束。

        /// <summary>
        /// 绘制随机分布的二维点云效果。
        /// </summary>
        private void DrawPointCloud()
        { // 点云方法开始。
            Canvas canvas = PointCloudCanvas; // 获取点云画布。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 尺寸不足时停止绘制。
            canvas.Children.Clear(); // 清除上一次绘制的点和坐标线。
            double cx = canvas.ActualWidth / 2; // 计算画布水平中心。
            double cy = canvas.ActualHeight / 2;
            AddLine(canvas, 14, cy, canvas.ActualWidth - 14, cy, Color.FromRgb(24, 48, 65), 1); // 添加水平中心线。
            AddLine(canvas, cx, 12, cx, canvas.ActualHeight - 12, Color.FromRgb(24, 48, 65), 1); // 添加垂直中心线。
            for (int i = 0; i < 190; i++) // 创建 190 个随机点。
            { // 点云循环开始。
                double angle = _random.NextDouble() * Math.PI * 2; // 随机选择一个圆周角度。
                double radius = Math.Sqrt(_random.NextDouble()); // 随机选择半径；开平方可使点分布更均匀。
                double x = cx + Math.Cos(angle) * radius * (canvas.ActualWidth * 0.39); // 将极坐标转换为横坐标。
                double y = cy + Math.Sin(angle) * radius * (canvas.ActualHeight * 0.36); // 将极坐标转换为纵坐标。
                double depth = _random.NextDouble(); // 随机生成点的深度，用于决定颜色和大小。
                Color color = depth > 0.72 ? Color.FromRgb(255, 178, 77) : Color.FromRgb(40, (byte)(165 + depth * 80), 237); // 深度较大时显示橙色，否则显示蓝绿色。
                AddEllipse(canvas, x, y, 2 + depth * 2, 2 + depth * 2, color, color); // 在计算位置绘制一个圆形点。
            } // 点云循环结束。
        } // 点云方法结束。

        /// <summary>
        /// 绘制加工工艺二维路线及工位标记。
        /// </summary>
        private void Draw2DPath()
        { // 二维路线图方法开始。
            Canvas canvas = Drawing2DCanvas; // 获取二维路线画布。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 尺寸不足时停止绘制。
            canvas.Children.Clear(); // 清除上一次绘制的网格、路线和站点。
            double width = canvas.ActualWidth; // 读取画布宽度。
            double height = canvas.ActualHeight;
            for (double x = 0; x <= width; x += 28) // 每隔 28 像素绘制一条垂直网格线。
                AddLine(canvas, x, 0, x, height, Color.FromRgb(17, 39, 54), 1); // 添加垂直网格线。
            for (double y = 0; y <= height; y += 28) // 每隔 28 像素绘制一条水平网格线。
                AddLine(canvas, 0, y, width, y, Color.FromRgb(17, 39, 54), 1); // 添加水平网格线。

            PointCollection route = new PointCollection // 创建路线经过的相对坐标点。
            { // 路线坐标集合开始。
                new Point(width * 0.12, height * 0.75), // 第 1 个点：左下方上料处。
                new Point(width * 0.28, height * 0.75), // 第 2 个点：向右到加工区。
                new Point(width * 0.28, height * 0.32), // 第 3 个点：向上到加工 A。
                new Point(width * 0.52, height * 0.32), // 第 4 个点：向右到检测区。
                new Point(width * 0.52, height * 0.66), // 第 5 个点：向下到加工 B。
                new Point(width * 0.78, height * 0.66), // 第 6 个点：向右到加工区末端。
                new Point(width * 0.78, height * 0.24), // 第 7 个点：向上到下料通道。
                new Point(width * 0.91, height * 0.24) // 第 8 个点：右侧下料处。
            }; // 路线坐标集合结束。
            canvas.Children.Add(new System.Windows.Shapes.Polyline { Points = route, Stroke = new SolidColorBrush(Color.FromArgb(45, 37, 207, 240)), StrokeThickness = 10, StrokeLineJoin = PenLineJoin.Round }); // 绘制较粗的半透明路线底色。
            canvas.Children.Add(new System.Windows.Shapes.Polyline { Points = route, Stroke = new SolidColorBrush(Color.FromRgb(42, 211, 238)), StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 5, 2 }, StrokeLineJoin = PenLineJoin.Round }); // 绘制明亮的虚线路径。

            string[] stations = { "上料", "加工 A", "检测", "加工 B", "下料" }; // 定义沿路线显示的工位名称。
            int[] indexes = { 0, 2, 3, 5, 7 }; // 定义工位名称对应的路线点索引。
            for (int i = 0; i < indexes.Length; i++) // 遍历所有工位。
            { // 工位循环开始。
                Point point = route[indexes[i]]; // 获取当前工位在路线上的坐标。
                AddEllipse(canvas, point.X - 5, point.Y - 5, 10, 10, Color.FromRgb(12, 29, 43), Color.FromRgb(76, 222, 243)); // 在工位位置绘制圆点。
                AddText(canvas, stations[i], point.X - 25, point.Y + 8, 55, 16, 9, Color.FromRgb(144, 181, 199), TextAlignment.Center); // 在圆点下方显示工位名称。
            } // 工位循环结束。
            AddText(canvas, "X  0–100", width - 78, height - 19, 70, 14, 8, Color.FromRgb(85, 121, 142), TextAlignment.Right); // 在右下角显示坐标范围说明。
        } // 二维路线图方法结束。

        /// <summary>
        /// 绘制可旋转和缩放的三维工件模型。
        /// </summary>
        private void Draw3DModel()
        { // 三维模型绘制方法开始。
            Canvas canvas = Model3DCanvas; // 获取三维模型画布。
            if (canvas.ActualWidth < 20 || canvas.ActualHeight < 20) return; // 尺寸不足时停止绘制。
            canvas.Children.Clear(); // 清除上一次绘制的模型、边线和坐标轴。
            double scale = Math.Min(canvas.ActualWidth / 175, canvas.ActualHeight / 145) * _modelZoom; // 根据画布和缩放倍数计算比例。
            double cx = canvas.ActualWidth * 0.5;
            double cy = canvas.ActualHeight * 0.53; // 将模型稍微下移到画布中心附近。
            Point3D[] vertices = // 定义长方体的 8 个三维顶点。
            { // 顶点数组开始。
                new Point3D(-48, -32, -30), new Point3D(48, -32, -30), // 定义后侧面的左下角和右下角。
                new Point3D(48, 32, -30), new Point3D(-48, 32, -30), // 定义后侧面的右上角和左上角。
                new Point3D(-48, -32, 30), new Point3D(48, -32, 30), // 定义前侧面的左下角和右下角。
                new Point3D(48, 32, 30), new Point3D(-48, 32, 30) // 定义前侧面的右上角和左上角。
            }; // 顶点数组结束。
            Point[] projected = new Point[vertices.Length]; // 创建二维投影点数组，用于画到 Canvas 上。
            for (int i = 0; i < vertices.Length; i++) // 遍历全部三维顶点。
                projected[i] = ProjectModelPoint(vertices[i], cx, cy, scale); // 将三维顶点旋转、缩放并投影成二维坐标。

            AddPolygon(canvas, new[] { projected[4], projected[5], projected[6], projected[7] }, Color.FromRgb(20, 91, 116)); // 绘制模型的正面。
            AddPolygon(canvas, new[] { projected[1], projected[2], projected[6], projected[5] }, Color.FromRgb(16, 69, 92)); // 绘制模型的右侧面。
            AddPolygon(canvas, new[] { projected[3], projected[2], projected[6], projected[7] }, Color.FromRgb(12, 47, 67)); // 绘制模型的顶部或侧面。

            int[,] edges = { { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 }, { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } }; // 定义每条边连接的两个顶点编号。
            for (int i = 0; i < edges.GetLength(0); i++) // 遍历全部 12 条边。
                AddLine(canvas, projected[edges[i, 0]].X, projected[edges[i, 0]].Y, projected[edges[i, 1]].X, projected[edges[i, 1]].Y, Color.FromRgb(42, 177, 205), 1.2); // 在两个投影顶点之间画边线。

            Point origin = ProjectModelPoint(new Point3D(0, 0, 0), cx, cy, scale); // 计算坐标轴原点位置。
            Point xAxis = ProjectModelPoint(new Point3D(65, 0, 0), cx, cy, scale); // 计算 X 轴终点位置。
            Point yAxis = ProjectModelPoint(new Point3D(0, 65, 0), cx, cy, scale); // 计算 Y 轴终点位置。
            Point zAxis = ProjectModelPoint(new Point3D(0, 0, 65), cx, cy, scale); // 计算 Z 轴终点位置。
            AddLine(canvas, origin.X, origin.Y, xAxis.X, xAxis.Y, Color.FromRgb(54, 199, 224), 1); // 绘制蓝色 X 轴。
            AddLine(canvas, origin.X, origin.Y, yAxis.X, yAxis.Y, Color.FromRgb(155, 140, 245), 1); // 绘制紫色 Y 轴。
            AddLine(canvas, origin.X, origin.Y, zAxis.X, zAxis.Y, Color.FromRgb(71, 213, 160), 1); // 绘制绿色 Z 轴。
            AddText(canvas, "X", xAxis.X, xAxis.Y, 12, 14, 8, Color.FromRgb(54, 199, 224), TextAlignment.Left); // 标注 X 轴名称。
            AddText(canvas, "Y", yAxis.X, yAxis.Y, 12, 14, 8, Color.FromRgb(155, 140, 245), TextAlignment.Left); // 标注 Y 轴名称。
            AddText(canvas, "Z", zAxis.X, zAxis.Y, 12, 14, 8, Color.FromRgb(71, 213, 160), TextAlignment.Left); // 标注 Z 轴名称。
            AddText(canvas, "工件 #" + (100 + _tick % 900).ToString("000", CultureInfo.InvariantCulture), 5, canvas.ActualHeight - 17, canvas.ActualWidth - 10, 14, 8, Color.FromRgb(104, 140, 159), TextAlignment.Center); // 在底部显示变化的工件编号。
        } // 三维模型绘制方法结束。

        /// <summary>
        /// 将三维坐标旋转、缩放后投影为二维画布坐标。
        /// </summary>
        /// <param name="point">需要投影的三维坐标。</param>
        /// <param name="centerX">画布水平中心坐标。</param>
        /// <param name="centerY">画布垂直中心坐标。</param>
        /// <param name="scale">模型缩放比例。</param>
        /// <returns>投影后的二维坐标。</returns>
        private Point ProjectModelPoint(Point3D point, double centerX, double centerY, double scale)
        { // 三维投影方法开始。
            double cosYaw = Math.Cos(_modelYaw); // 提前计算水平旋转角度的余弦值。
            double sinYaw = Math.Sin(_modelYaw); // 提前计算水平旋转角度的正弦值。
            double cosPitch = Math.Cos(_modelPitch); // 提前计算上下旋转角度的余弦值。
            double sinPitch = Math.Sin(_modelPitch); // 提前计算上下旋转角度的正弦值。
            double rotatedX = point.X * cosYaw + point.Z * sinYaw; // 先绕 Y 轴旋转，计算旋转后的 X 坐标。
            double rotatedZ = -point.X * sinYaw + point.Z * cosYaw; // 同时计算水平旋转后的 Z 坐标深度。
            double rotatedY = point.Y * cosPitch - rotatedZ * sinPitch; // 再绕 X 方向旋转，计算最终 Y 坐标。
            return new Point(centerX + rotatedX * scale, centerY - rotatedY * scale); // 缩放并从画布中心偏移，转换为二维点。
        } // 三维投影方法结束。

        /// <summary>
        /// 鼠标按下左键时开始拖动三维模型。
        /// </summary>
        /// <param name="sender">触发事件的三维画布。</param>
        /// <param name="e">鼠标按键事件数据。</param>
        private void Model3DCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        { // 左键按下事件开始。
            _isDraggingModel = true; // 设置拖动状态为真。
            _lastModelMousePosition = e.GetPosition(Model3DCanvas); // 保存开始拖动时的鼠标位置。
            Model3DCanvas.CaptureMouse(); // 捕获鼠标，即使移出画布也继续接收事件。
            Model3DCanvas.Cursor = Cursors.SizeAll; // 显示可移动的十字光标。
            e.Handled = true; // 表示已处理该鼠标事件。
        } // 左键按下事件结束。

        /// <summary>
        /// 鼠标移动时更新三维模型的旋转角度。
        /// </summary>
        /// <param name="sender">触发事件的三维画布。</param>
        /// <param name="e">鼠标移动事件数据。</param>
        private void Model3DCanvas_MouseMove(object sender, MouseEventArgs e)
        { // 鼠标移动事件开始。
            if (!_isDraggingModel) return; // 未按住左键时不执行旋转。
            Point position = e.GetPosition(Model3DCanvas); // 获取当前鼠标位置。
            _modelYaw += (position.X - _lastModelMousePosition.X) * 0.012; // 根据左右移动距离改变水平旋转角度。
            _modelPitch = Math.Max(-1.35, Math.Min(1.35, _modelPitch + (position.Y - _lastModelMousePosition.Y) * 0.012)); // 根据上下移动距离改变角度，并限制最大倾斜范围。
            _lastModelMousePosition = position; // 保存本次位置，作为下一次移动的起点。
            Draw3DModel(); // 立即根据新角度重绘三维模型。
        } // 鼠标移动事件结束。

        /// <summary>
        /// 鼠标松开左键时结束三维模型拖动。
        /// </summary>
        /// <param name="sender">触发事件的三维画布。</param>
        /// <param name="e">鼠标按键事件数据。</param>
        private void Model3DCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        { // 左键松开事件开始。
            EndModelDrag(); // 统一结束拖动并恢复光标。
        } // 左键松开事件结束。

        /// <summary>
        /// 鼠标捕获意外丢失时结束三维模型拖动。
        /// </summary>
        /// <param name="sender">触发事件的三维画布。</param>
        /// <param name="e">鼠标捕获事件数据。</param>
        private void Model3DCanvas_LostMouseCapture(object sender, MouseEventArgs e)
        {
            EndModelDrag();
        }

        /// <summary>
        /// 结束三维模型拖动状态并恢复鼠标光标。
        /// </summary>
        private void EndModelDrag()
        {
            _isDraggingModel = false;
            if (Model3DCanvas.IsMouseCaptured)
                Model3DCanvas.ReleaseMouseCapture();
            Model3DCanvas.Cursor = Cursors.Hand;
        }

        /// <summary>
        /// 滚轮滚动时缩放三维模型。
        /// </summary>
        /// <param name="sender">触发事件的三维画布。</param>
        /// <param name="e">鼠标滚轮事件数据。</param>
        private void Model3DCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        { // 滚轮事件开始。
            _modelZoom = Math.Max(0.55, Math.Min(2.5, _modelZoom * (e.Delta > 0 ? 1.1 : 0.9))); // 向前放大、向后缩小，并限制缩放范围。
            Draw3DModel(); // 按新缩放倍数重绘模型。
            e.Handled = true; // 表示已处理该滚轮事件。
        } // 滚轮事件结束。

        /// <summary>
        /// 在指定画布上创建并添加多边形。
        /// </summary>
        /// <param name="canvas">用于绘制的画布。</param>
        /// <param name="points">多边形顶点集合。</param>
        /// <param name="fill">多边形填充颜色。</param>
        private static void AddPolygon(Canvas canvas, IEnumerable<Point> points, Color fill)
        { // 多边形辅助方法开始。
            Polygon polygon = new Polygon { Points = new PointCollection(points), Fill = new SolidColorBrush(fill), Stroke = new SolidColorBrush(Color.FromRgb(42, 177, 205)), StrokeThickness = 1.2 }; // 设置多边形顶点、填充色和边框色。
            canvas.Children.Add(polygon); // 将多边形添加到指定画布。
        } // 多边形辅助方法结束。

        /// <summary>
        /// 用户点击导航按钮时切换选中状态并更新窗口标题。
        /// </summary>
        /// <param name="sender">触发事件的导航按钮。</param>
        /// <param name="e">路由事件数据。</param>
        private void NavButton_Click(object sender, RoutedEventArgs e)
        { // 导航按钮事件开始。
            Button selected = sender as Button; // 获取实际被点击的按钮。
            if (selected == null) return; // 如果事件来源不是按钮，则直接退出。
            StackPanel navigation = selected.Parent as StackPanel; // 获取按钮所在的导航面板。
            if (navigation != null) // 只有找到导航面板时才更新全部按钮。
            { // 导航面板处理块开始。
                foreach (Button button in navigation.Children.OfType<Button>()) // 遍历导航面板中的每个按钮。
                    button.Background = new SolidColorBrush(Color.FromRgb(16, 34, 53)); // 将所有按钮恢复为普通深色背景。
            } // 导航面板处理块结束。
            selected.Background = new SolidColorBrush(Color.FromRgb(8, 127, 155)); // 将当前按钮设置为高亮背景。
            Title = "星环 · 智能制造数据中心 — " + selected.Content; // 在窗口标题中显示当前导航名称。
        } // 导航按钮事件结束。

        /// <summary>
        /// 将设备数据导出为 CSV 文件并提示保存位置。
        /// </summary>
        /// <param name="sender">触发事件的导出按钮。</param>
        /// <param name="e">路由事件数据。</param>
        private void ExportButton_Click(object sender, RoutedEventArgs e)
        { // 导出事件开始。
            Microsoft.Win32.SaveFileDialog dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = "设备状态_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture),
                DefaultExt = ".csv",
                Filter = "CSV 文件 (*.csv)|*.csv"
            };

            if (dialog.ShowDialog() != true) return;

            StringBuilder csv = new StringBuilder(); // 创建用于拼接 CSV 文本的字符串构造器。
            csv.AppendLine("设备,状态,温度,效率"); // 写入 CSV 表头。
            foreach (DeviceRow device in _devices) // 遍历每一台设备。
                csv.AppendLine(string.Join(",", CsvField(device.Name), CsvField(device.State), CsvField(device.Temperature), CsvField(device.Efficiency))); // 将设备字段拼接成一行并自动处理逗号和引号。

            try
            {
                File.WriteAllText(dialog.FileName, csv.ToString(), new UTF8Encoding(true));
                MessageBox.Show("模拟数据已导出：\n" + dialog.FileName, "导出完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show("导出失败：\n" + exception.Message, "导出失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        } // 导出事件结束。

        /// <summary>
        /// 将字符串安全格式化为一个 CSV 字段。
        /// </summary>
        /// <param name="value">需要格式化的原始字符串。</param>
        /// <returns>带双引号并转义内部引号的字符串。</returns>
        private static string CsvField(string value)
        { // CSV 字段处理方法开始。
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\""; // 用双引号包裹内容，并把内部引号替换成两个引号。
        } // CSV 字段处理方法结束。

        /// <summary>
        /// 用户点击重置视图按钮时重新绘制全部内容。
        /// </summary>
        /// <param name="sender">触发事件的重置按钮。</param>
        /// <param name="e">路由事件数据。</param>
        private void ResetView_Click(object sender, RoutedEventArgs e)
        { // 重置视图事件开始。
            RedrawAllCharts(); // 调用统一重绘方法刷新所有图表和模型。
        } // 重置视图事件结束。

        /// <summary>
        /// 根据数值生成冷色到暖色的热力颜色。
        /// </summary>
        /// <param name="amount">介于 0 到 1 之间的温度比例。</param>
        /// <returns>对应的热力颜色。</returns>
        private static Color HeatColor(double amount)
        { // 热力颜色方法开始。
            amount = Math.Max(0, Math.Min(1, amount)); // 将数值限制在合法的 0 到 1 范围内。
            if (amount < 0.5) // 当数值低于一半时使用冷色渐变。
                return Color.FromRgb((byte)(25 + amount * 60), (byte)(105 + amount * 220), (byte)(185 - amount * 90)); // 混合蓝绿色。
            double hot = (amount - 0.5) * 2; // 将高温区的数值重新映射到 0 到 1。
            return Color.FromRgb((byte)(55 + hot * 195), (byte)(215 - hot * 105), (byte)(140 - hot * 105)); // 混合黄色到橙红色。
        } // 热力颜色方法结束。

        /// <summary>
        /// 在指定画布上创建并添加直线。
        /// </summary>
        /// <param name="canvas">用于绘制的画布。</param>
        /// <param name="x1">起点横坐标。</param>
        /// <param name="y1">起点纵坐标。</param>
        /// <param name="x2">终点横坐标。</param>
        /// <param name="y2">终点纵坐标。</param>
        /// <param name="color">直线颜色。</param>
        /// <param name="thickness">直线粗细。</param>
        private static void AddLine(Canvas canvas, double x1, double y1, double x2, double y2, Color color, double thickness)
        { // 直线辅助方法开始。
            canvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = new SolidColorBrush(color), StrokeThickness = thickness }); // 设置起点、终点、颜色和粗细并添加到画布。
        } // 直线辅助方法结束。

        /// <summary>
        /// 在指定画布上创建并添加椭圆或圆形。
        /// </summary>
        /// <param name="canvas">用于绘制的画布。</param>
        /// <param name="x">椭圆左侧坐标。</param>
        /// <param name="y">椭圆顶部坐标。</param>
        /// <param name="width">椭圆宽度。</param>
        /// <param name="height">椭圆高度。</param>
        /// <param name="fill">填充颜色。</param>
        /// <param name="stroke">边框颜色。</param>
        private static void AddEllipse(Canvas canvas, double x, double y, double width, double height, Color fill, Color stroke)
        { // 圆形辅助方法开始。
            Ellipse ellipse = new Ellipse { Width = width, Height = height, Fill = new SolidColorBrush(fill), Stroke = new SolidColorBrush(stroke), StrokeThickness = 0.5 }; // 设置椭圆尺寸、填充色和边框。
            Canvas.SetLeft(ellipse, x); // 设置椭圆左侧位置。
            Canvas.SetTop(ellipse, y); // 设置椭圆顶部位置。
            canvas.Children.Add(ellipse); // 将椭圆添加到画布。
        } // 圆形辅助方法结束。

        /// <summary>
        /// 在指定画布上创建并添加文字标签。
        /// </summary>
        /// <param name="canvas">用于绘制的画布。</param>
        /// <param name="text">要显示的文字。</param>
        /// <param name="x">文字区域左侧坐标。</param>
        /// <param name="y">文字区域顶部坐标。</param>
        /// <param name="width">文字区域宽度。</param>
        /// <param name="height">文字区域高度。</param>
        /// <param name="fontSize">文字大小。</param>
        /// <param name="color">文字颜色。</param>
        /// <param name="alignment">文字水平对齐方式。</param>
        private static void AddText(Canvas canvas, string text, double x, double y, double width, double height, double fontSize, Color color, TextAlignment alignment)
        { // 文字辅助方法开始。
            TextBlock label = new TextBlock { Text = text, Width = width, Height = height, FontSize = fontSize, Foreground = new SolidColorBrush(color), TextAlignment = alignment, TextTrimming = TextTrimming.CharacterEllipsis }; // 设置文字内容、尺寸、颜色和对齐方式。
            Canvas.SetLeft(label, x); // 设置文字左侧位置。
            Canvas.SetTop(label, y); // 设置文字顶部位置。
            canvas.Children.Add(label); //将文字标签添加到画布。
        } // 文字辅助方法结束。

        private sealed class DeviceRow // 定义设备表格使用的数据行类型。
        { // 设备数据类开始。
            public string Name { get; set; } // 设备名称；get 用于读取，set 用于设置。
            public string State { get; set; } // 设备运行状态；get 用于读取，set 用于设置。
            public double TemperatureValue { get; set; } // 温度原始数值，便于后续计算。
            public double EfficiencyValue { get; set; } // 效率原始数值，便于后续计算。
            public string Temperature { get { return TemperatureValue.ToString("F1", CultureInfo.InvariantCulture) + "°"; } } // 将温度格式化为一位小数并增加摄氏度符号。（加上 CultureInfo.InvariantCulture：小数点永远是点 .，输出稳定统一。）
            public string Efficiency { get { return EfficiencyValue.ToString("F1", CultureInfo.InvariantCulture) + "%"; } } // 将效率格式化为一位小数并增加百分号。
        } // 设备数据类结束。
    }
}
