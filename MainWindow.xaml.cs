using System.IO;
using System.IO.Ports;
using System.Text;
using System.Windows;
using System.Windows.Threading;


namespace SerialTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private SerialPort _serialPort;

        private bool _isHexReceive = false;
        private bool _isHexSend = false;
        private bool _isShowTime = false;
        private bool _isShowSend = false;
        private bool _isChangeLine = false;
        private int _protocol = 0;

        public MainWindow()
        {
            InitializeComponent();
            InitalizeSerialPort();
            InitializeBaudRate();
            InitializeDataBitsComboBox();
            InitializePrityComboBox();
            InitializeStopComboBox();
            InitializeFlowControlComboBox();
            InitializeReceiveAndSendSetting();
            LoadingSetting();
        }

        private async void Window_Closed(object sender, EventArgs e)
        {
            await SaveSetting();
            _serialPort.Close();
        }

        /// <summary>
        /// 初始化串口对象并注册事件处理程序
        /// </summary>
        private void InitalizeSerialPort()
        {
            _serialPort = new SerialPort();
            _serialPort.DataReceived += SerialPort_DataReceived;
            _serialPort.ErrorReceived += SerialPort_ErrorReceived;
        }

        /// <summary>
        /// 初始化波特率ComboBox的方法，设置常用的波特率选项并默认选择第一个选项
        /// </summary>
        private void InitializeBaudRate()
        {
            int[] baudRate = [9600, 19200, 38400, 57600, 115200];
            baudRateComboBox.ItemsSource = baudRate;
            baudRateComboBox.SelectedIndex = 0;
        }

        /// <summary>
        /// 初始化数据位ComboBox的方法，设置常用的数据位选项并默认选择8位
        /// </summary>
        private void InitializeDataBitsComboBox()
        {
            int[] dataBitsOptions = [5, 6, 7, 8];
            dataBitsComboBox.ItemsSource = dataBitsOptions;
            dataBitsComboBox.SelectedIndex = 3;
        }

        /// <summary>
        /// 初始化校验位ComboBox的方法，设置常用的校验位选项并默认选择“None”
        /// </summary>
        private void InitializePrityComboBox()
        {
            string[] parityOptions = ["None", "Even", "Odd", "Mark", "Space"];
            parityComboBox.ItemsSource = parityOptions;
            parityComboBox.SelectedIndex = 0;
        }

        /// <summary>
        /// 初始化停止位ComboBox的方法，设置常用的停止位选项并默认选择1位
        /// </summary>
        private void InitializeStopComboBox()
        {
            double[] stopBitsOptions = [1, 1.5, 2];
            stopComboBox.ItemsSource = stopBitsOptions;
            stopComboBox.SelectedIndex = 0;
        }

        /// <summary>
        /// 初始化流控ComboBox的方法，设置常用的流控选项并默认选择“None”
        /// </summary>
        private void InitializeFlowControlComboBox()
        {
            string[] flowControlOptions = ["None", "RTS/CTS", "XON/XOFF"];
            handshakeComboBox.ItemsSource = flowControlOptions;
            handshakeComboBox.SelectedIndex = 0;
        }

        private void InitializeReceiveAndSendSetting()
        {
            Ascii_Receive.IsChecked = true;
            Hex_Receive.IsChecked = false;
            Ascii_Send.IsChecked = true;
            Hex_Send.IsChecked = false;
        }

        /// <summary>
        /// 数据接收事件处理程序，当串口接收到数据时触发，读取数据并追加到缓冲区
        /// </summary>
        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                byte[] buffer = new byte[_serialPort.BytesToRead];
                _serialPort.Read(buffer, 0, buffer.Length);
                if (_protocol == 2)
                {
                    Task.Run(() =>
                    {
                        if(ProtocolHelper.AnalysisPack(buffer, out byte cmd, out byte[] resData))
                        {
                            string AnalysisRes = $"【命令】: {cmd}{Environment.NewLine}【数据】: {ConverterHelper.BytesToHex(resData)}";
                            Dispatcher.Invoke(() =>
                            {
                                protocol.AppendText(AnalysisRes + "\r");
                            });
                        }
                        else
                        {
                            Dispatcher.Invoke(() =>
                            {
                                protocol.AppendText("数据包解析失败\r");
                            });

                        }

                    });
                }
                string data = _isHexReceive == true ? ConverterHelper.BytesToHex(buffer) : Encoding.ASCII.GetString(buffer);
                if (_isShowTime) data = $"[{DateTime.Now:HH:mm:ss}] {data}";
                if (_isShowSend) data = $"[Rx] {data}";
                if (_isChangeLine) data += "\r";
                Dispatcher.Invoke(() =>
                {
                    receive.AppendText(data);
                });
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"数据接收错误: {ex.Message}");
                });
            }
        }

        /// <summary>
        /// 错误接收事件处理程序，当串口发生错误时触发，显示错误信息
        /// </summary>
        private void SerialPort_ErrorReceived(object sender, SerialErrorReceivedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                MessageBox.Show($"串口错误: {e.EventType}");
            });
        }

        /// <summary>
        /// 扫描按钮事件处理程序，点击后获取可用串口列表并更新UI
        /// </summary>
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            GetSerialPortsData();
        }

        /// <summary>
        /// 获取可用串口列表的方法
        /// </summary>
        private void GetSerialPortsData()
        {
            try
            {
                var ports = SerialPort.GetPortNames();

                serialportComboBox.ItemsSource = ports;

                if (ports.Length > 0)
                {
                    serialportComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"串口扫描错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 连接按钮事件处理程序，点击后根据当前连接状态执行连接或断开操作，如果当前串口已打开则关闭串口并更新按钮文本为“连接”，否则尝试打开串口并更新按钮文本为“断开”，同时启动定时器以便定期检查数据缓冲区
        /// </summary>
        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            if (_serialPort.IsOpen)
            {
                _serialPort.Close();
                connectButton.Content = "连接";
            }
            else
            {
                if (serialportComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请选择一个串口");
                    return;
                }
                else if (baudRateComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请选择波特率");
                    return;
                }
                else if (dataBitsComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请选择数据位");
                    return;

                }
                else if (parityComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请选择校验位");
                    return;
                }
                else if (stopComboBox.SelectedItem == null)
                {
                    MessageBox.Show("请选择停止位");
                    return;
                }

                try
                {
                    _serialPort.PortName = serialportComboBox.SelectedItem.ToString();
                    _serialPort.BaudRate = (int)baudRateComboBox.SelectedItem;
                    _serialPort.Parity = parityComboBox.SelectedIndex switch
                    {
                        0 => Parity.None,
                        1 => Parity.Even,
                        2 => Parity.Odd,
                        3 => Parity.Mark,
                        4 => Parity.Space,
                        _ => Parity.None
                    };
                    _serialPort.DataBits = (int)dataBitsComboBox.SelectedItem;
                    _serialPort.StopBits = stopComboBox.SelectedIndex switch
                    {
                        0 => StopBits.One,
                        1 => StopBits.OnePointFive,
                        2 => StopBits.Two,
                        _ => StopBits.One
                    };
                    _serialPort.Handshake = handshakeComboBox.SelectedIndex switch
                    {
                        0 => Handshake.None,
                        1 => Handshake.RequestToSend,
                        2 => Handshake.XOnXOff,
                        _ => Handshake.None,
                    };
                    _serialPort.Open();
                    connectButton.Content = "断开";
                    MessageBox.Show($"成功连接到 {_serialPort.PortName}，波特率 {_serialPort.BaudRate}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"连接错误: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 发送按钮事件处理程序，点击后检查串口是否已连接，如果未连接则提示用户先连接串口；如果输入数据为空则提示用户输入要发送的数据；否则使用Task.Run在后台线程执行串口写操作，避免阻塞UI线程，并在发生异常时显示错误信息
        /// </summary>
        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            if (!_serialPort.IsOpen)
            {
                MessageBox.Show("请先连接串口");
                return;
            }
            string dataToSend = sendText.Text;
            if (string.IsNullOrEmpty(dataToSend))
            {
                MessageBox.Show("请输入要发送的数据");
                return;
            }
            byte[] dataByteToSend = [];;
            if (_isHexSend)
            {
                dataByteToSend = ConverterHelper.HexToBytes(dataToSend);
            }
            else
            {
                dataByteToSend = Encoding.ASCII.GetBytes(dataToSend);
            }
            try
            {
                await Task.Run(() =>
                {
                    _serialPort.Write(dataByteToSend, 0, dataByteToSend.Length);
                });
                string data = dataToSend;
                if (_isShowTime) data = $"[{DateTime.Now:HH:mm:ss}] {data}";
                if (_isShowSend) data = $"[Tx] {data}";
                if (_isChangeLine) data += "\r";

                Dispatcher.Invoke(() =>
                {
                    receive.AppendText(data);
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"发送错误: {ex.Message}");
            }

        }

        private void Ascii_Receive_Checked(object sender, RoutedEventArgs e)
        {
            Hex_Receive.IsChecked = false;
        }

        private void Hex_Receive_Checked(object sender, RoutedEventArgs e)
        {
            _isHexReceive = true;
            Ascii_Receive.IsChecked = false;
        }

        private void showSend_Checked(object sender, RoutedEventArgs e)
        {
            if (showSend.IsChecked == true)
            {
                _isShowSend = true;
            }
            else
            {
                _isShowSend = false;
            }
        }

        private void showTime_Checked(object sender, RoutedEventArgs e)
        {
            if (showTime.IsChecked == true)
            {
                _isShowTime = true;
            }
            else
            {
                _isShowTime = false;
            }
        }

        private void changeLine_Checked(object sender, RoutedEventArgs e)
        {
            if (changeLine.IsChecked == true)
            {
                _isChangeLine = true;
            }
            else
            {
                _isChangeLine = false;
            }
        }

        private void Ascii_Send_Checked(object sender, RoutedEventArgs e)
        {
            Hex_Send.IsChecked = false;
            _isHexSend = false;
        }

        private void Hex_Send_Checked(object sender, RoutedEventArgs e)
        {
            Ascii_Send.IsChecked = false;
            _isHexSend = true;
        }

        private async Task SaveSetting()
        {
            var settings = new SerialPortConfig
            {
                PortName = serialportComboBox.SelectedItem.ToString() ?? "",
                BaudRate = (int)(baudRateComboBox.SelectedItem ?? 9600),
                DataBits = (int)(dataBitsComboBox.SelectedItem ?? 8),
                Parity = parityComboBox.SelectedItem.ToString() ?? "",
                StopBits = (double)stopComboBox.SelectedItem,
                IsHexReceive = Hex_Receive.IsChecked == true,
                Handshake = stopComboBox.SelectedItem.ToString() ?? "",
                IsHexSend = Hex_Send.IsChecked == true,
                ShowSend = showSend.IsChecked == true,
                ShowTime = showTime.IsChecked == true,
                ChangeLine = changeLine.IsChecked == true,
                Protocol = _protocol,
            };

            try
            {
                string json = System.Text.Json.JsonSerializer.Serialize(settings);
                await File.WriteAllTextAsync("settings.json", json);
                MessageBox.Show("设置已保存");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存设置错误: {ex.Message}");
            }
        }

        private async Task LoadingSetting()
        {
            try
            {
                if (File.Exists("settings.json"))
                {
                    string json = await File.ReadAllTextAsync("settings.json");
                    var settings = System.Text.Json.JsonSerializer.Deserialize<SerialPortConfig>(json);
                    if (settings != null)
                    {
                        serialportComboBox.SelectedItem = settings.PortName;
                        baudRateComboBox.SelectedItem = settings.BaudRate;
                        dataBitsComboBox.SelectedItem = settings.DataBits;
                        parityComboBox.SelectedItem = settings.Parity;
                        stopComboBox.SelectedItem = settings.StopBits;
                        handshakeComboBox.SelectedItem = settings.Handshake;
                        Hex_Receive.IsChecked = settings.IsHexReceive;
                        Hex_Send.IsChecked = settings.IsHexSend;
                        showSend.IsChecked = settings.ShowSend;
                        showTime.IsChecked = settings.ShowTime;
                        changeLine.IsChecked = settings.ChangeLine;
                        _isHexReceive = settings.IsHexReceive;
                        _isHexSend = settings.IsHexSend;
                        _protocol = settings.Protocol;
                        if (_protocol == 0) ProtocolNone.IsChecked = true;
                        if (_protocol == 1) ProtocolModbus.IsChecked = true;
                        if (_protocol == 2) ProtocolDiy.IsChecked = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载设置错误: {ex.Message}");
            }
        }

        private void ProtocolNone_Checked(object sender, RoutedEventArgs e)
        {
            _protocol = 0;
            ProtocolDiy.IsChecked = false;
        }


        private void ProtocolDiy_Checked(object sender, RoutedEventArgs e)
        {
            _protocol = 2;
            ProtocolNone.IsChecked = false;
        }
    }
}