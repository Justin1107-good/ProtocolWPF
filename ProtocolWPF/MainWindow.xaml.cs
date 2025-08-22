using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace ProtocolWPF
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private ObservableCollection<CANMessage> _messages = new ObservableCollection<CANMessage>();
        public ObservableCollection<CANMessage> Messages
        {
            get => _messages;
            set
            {
                _messages = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Messages)));
            }
        }

        private CANMessage _selectedMessage;
        public CANMessage SelectedMessage
        {
            get => _selectedMessage;
            set
            {
                _selectedMessage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedMessage)));
                UpdateDetails();
            }
        }

        private string _filterText;
        public string FilterText
        {
            get => _filterText;
            set
            {
                _filterText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilterText)));
                ApplyFilter();
            }
        }

        private string _detailsText;
        public string DetailsText
        {
            get => _detailsText;
            set
            {
                _detailsText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DetailsText)));
            }
        }

        private string _selectedSignalType;
        public string SelectedSignalType
        {
            get => _selectedSignalType;
            set
            {
                _selectedSignalType = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedSignalType)));
            }
        }

        public string[] SignalTypes { get; } = new[] {"Float", "Int", "Bool" };

        private DispatcherTimer _randomTimer;
        private Random _random = new Random();
        private List<CANMessage> _allMessages = new List<CANMessage>();

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            SelectedSignalType = SignalTypes[0];

            // Start random message simulator
            _randomTimer = new DispatcherTimer();
            _randomTimer.Interval = TimeSpan.FromSeconds(1);
            _randomTimer.Tick += (s, e) => GenerateRandomMessage();
           
        }

        private void GenerateRandomMessage()
        {
            // ARINC825 ID: DevClass(8), SysAddr(8), MsgType(8), SubType(5)
            uint devClass = (uint)_random.Next(0, 256);
            uint sysAddr = (uint)_random.Next(0, 256);
            uint msgType = (uint)_random.Next(0, 256);
            uint subType = (uint)_random.Next(0, 32);
            uint id = (devClass << 21) | (sysAddr << 13) | (msgType << 5) | subType;

            byte dlc = (byte)(SelectedSignalType == "Float" ? 4 : SelectedSignalType == "Int" ? 4 : 1);
            byte[] data = new byte[dlc];

            if (SelectedSignalType == "Float")
            {
                float value = (float)_random.NextDouble() * 100;
                BitConverter.GetBytes(value).CopyTo(data, 0);
            }
            else if (SelectedSignalType == "Int")
            {
                int value = _random.Next(-1000, 1000);
                BitConverter.GetBytes(value).CopyTo(data, 0);
            }
            else
            {
                data[0] = (byte)(_random.Next(0, 2));
            }

            var message = new CANMessage
            {
                Timestamp = DateTime.Now,
                ID = id,
                DLC = dlc,
                Data = data,
                IsExtended = true
            };

            AddMessage(message);
        }

        private void AddMessage(CANMessage message)
        {
            Dispatcher.Invoke(() =>
            {
                _allMessages.Add(message);
                Messages.Add(message);
            });
        }

        private void ApplyFilter()
        {
            Dispatcher.Invoke(() =>
            {
                if (string.IsNullOrWhiteSpace(FilterText))
                {
                    Messages = new ObservableCollection<CANMessage>(_allMessages);
                }
                else
                {
                    var filtered = _allMessages.Where(m => m.IDHex.Contains(FilterText.ToUpper()) ||
                                                           BitConverter.ToString(m.Data).Contains(FilterText.ToUpper()));
                    Messages = new ObservableCollection<CANMessage>(filtered);
                }
            });
        }

        private void UpdateDetails()
        {
            if (SelectedMessage != null)
            {
                uint devClass = (SelectedMessage.ID >> 21) & 0xFF;
                uint sysAddr = (SelectedMessage.ID >> 13) & 0xFF;
                uint msgType = (SelectedMessage.ID >> 5) & 0xFF;
                uint subType = SelectedMessage.ID & 0x1F;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Timestamp: {SelectedMessage.Timestamp}");
                sb.AppendLine($"ID: {SelectedMessage.IDHex}");
                sb.AppendLine($"DevClass: 0x{devClass:X2} ({devClass})");
                sb.AppendLine($"SysAddr: 0x{sysAddr:X2} ({sysAddr})");
                sb.AppendLine($"MsgType: 0x{msgType:X2} ({msgType})");
                sb.AppendLine($"SubType: 0x{subType:X2} ({subType})");
                sb.AppendLine($"DLC: {SelectedMessage.DLC}");
                sb.AppendLine($"Data: {SelectedMessage.DataHex}");

                // Parse data based on signal type
                if (SelectedMessage.DLC > 0)
                {
                    try
                    {
                        //string parsedValue = SelectedSignalType switch
                        //{
                        //    "Float" when SelectedMessage.DLC >= 4 => BitConverter.ToSingle(SelectedMessage.Data, 0).ToString("F2"),
                        //    "Int" when SelectedMessage.DLC >= 4 => BitConverter.ToInt32(SelectedMessage.Data, 0).ToString(),
                        //    "Bool" => (SelectedMessage.Data[0] != 0).ToString(),
                        //    _ => "Invalid data for parsing"
                        //};
                        string parsedValue;
                        switch (SelectedSignalType)
                        {
                             
                            case "Float":
                                if (SelectedMessage.DLC >= 4)
                                    parsedValue = BitConverter.ToSingle(SelectedMessage.Data, 0).ToString("F2");
                                else
                                    parsedValue = "Invalid data for parsing";
                                break;
                            case "Int":
                                if (SelectedMessage.DLC >= 4)
                                    parsedValue = BitConverter.ToInt32(SelectedMessage.Data, 0).ToString();
                                else
                                    parsedValue = "Invalid data for parsing";
                                break;
                            case "Bool":
                                parsedValue = (SelectedMessage.Data[0] != 0).ToString();
                                break;
                            
                            default:
                                parsedValue = "Invalid data for parsing";
                                break;
                        }
                        sb.AppendLine($"Parsed Value ({SelectedSignalType}): {parsedValue}");
                    }
                    catch
                    {
                        sb.AppendLine("Parsed Value: Error parsing data");
                    }
                }

                DetailsText = sb.ToString();
            }
            else
            {
                DetailsText = string.Empty;
            }
        }

        private void SendManualMessage_Click(object sender, RoutedEventArgs e)
        {
            if (uint.TryParse(txtDevClass.Text, System.Globalization.NumberStyles.HexNumber, null, out uint devClass) &&
                uint.TryParse(txtSysAddr.Text, System.Globalization.NumberStyles.HexNumber, null, out uint sysAddr) &&
                uint.TryParse(txtMsgType.Text, System.Globalization.NumberStyles.HexNumber, null, out uint msgType) &&
                uint.TryParse(txtSubType.Text, System.Globalization.NumberStyles.HexNumber, null, out uint subType) &&
                devClass <= 0xFF && sysAddr <= 0xFF && msgType <= 0xFF && subType <= 0x1F)
            {
                uint id = (devClass << 21) | (sysAddr << 13) | (msgType << 5) | subType;
                byte dlc = (byte)(SelectedSignalType == "Float" ? 4 : SelectedSignalType == "Int" ? 4 : 1);
                byte[] data = new byte[dlc];

                try
                {
                    switch (SelectedSignalType)
                    {
                        case "Float":
                            if (float.TryParse(txtValue.Text, out float floatValue))
                                BitConverter.GetBytes(floatValue).CopyTo(data, 0);
                            else throw new Exception("Invalid float");
                            break;
                        case "Int":
                            if (int.TryParse(txtValue.Text, out int intValue))
                                BitConverter.GetBytes(intValue).CopyTo(data, 0);
                            else throw new Exception("Invalid int");
                            break;
                        case "Bool":
                            if (bool.TryParse(txtValue.Text, out bool boolValue))
                                data[0] = (byte)(boolValue ? 1 : 0);
                            else throw new Exception("Invalid bool");
                            break;

                       
                    }

                    var message = new CANMessage
                    {
                        Timestamp = DateTime.Now,
                        ID = id,
                        DLC = dlc,
                        Data = data,
                        IsExtended = true
                    };

                    AddMessage(message);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Invalid ID fields (DevClass, SysAddr, MsgType: 0-FF, SubType: 0-1F).");
            }
        }

        private void RunTestCase_Click(object sender, RoutedEventArgs e)
        {
            // Example test case: Send 3 messages with increasing temperature
            for (int i = 0; i < 3; i++)
            {
                uint id = (0x01 << 21) | (0x02 << 13) | (0x03 << 5) | 0x04; // Fixed ID
                byte[] data = BitConverter.GetBytes(20.0f + i * 5.0f);
                var message = new CANMessage
                {
                    Timestamp = DateTime.Now.AddSeconds(i),
                    ID = id,
                    DLC = 4,
                    Data = data,
                    IsExtended = true
                };
                AddMessage(message);
                Thread.Sleep(500); // Simulate delay
            }
        }

        private void ClearMessages_Click(object sender, RoutedEventArgs e)
        {
            _allMessages.Clear();
            Messages.Clear();
        }

        private void StartMessage_Click(object sender, RoutedEventArgs e)
        {
            _randomTimer.Start();
        }

        private void StopMessage_Click(object sender, RoutedEventArgs e)
        {
            _randomTimer.Stop();
            Thread.Sleep(500);
        }
    }

    public class CANMessage : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private DateTime _timestamp;
        public DateTime Timestamp
        {
            get => _timestamp;
            set
            {
                _timestamp = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Timestamp)));
            }
        }

        private uint _id;
        public uint ID
        {
            get => _id;
            set
            {
                _id = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ID)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IDHex)));
            }
        }

        public string IDHex => $"0x{ID:X8}";

        private byte _dlc;
        public byte DLC
        {
            get => _dlc;
            set
            {
                _dlc = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DLC)));
            }
        }

        private byte[] _data;
        public byte[] Data
        {
            get => _data;
            set
            {
                _data = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Data)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DataHex)));
            }
        }

        public string DataHex => BitConverter.ToString(Data ?? new byte[0]).Replace("-", " ");

        private bool _isExtended;
        public bool IsExtended
        {
            get => _isExtended;
            set
            {
                _isExtended = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExtended)));
            }
        }
    }
}
