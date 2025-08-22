using CommunityToolkit.Mvvm.ComponentModel;
using Kvaser.CanLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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

namespace SocketCAN.Iot.Device
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private CanBusHandler canBus = new CanBusHandler();
        StringBuilder sb = new StringBuilder();
      
        private DispatcherTimer _randomTimer;
        public MainWindow()
        {
            InitializeComponent();
         
            this.DataContext = canBus;
            _randomTimer = new DispatcherTimer();
            _randomTimer.Interval = TimeSpan.FromSeconds(1);
            _randomTimer.Tick += (s, e) => RXMessage();
            _randomTimer.Start();
            canBus.OpenChannel(1);
        }

        private async void RXMessage()
        {
           
            string rValue = string.Empty;
            await Task.Run(() =>
            {

                if (canBus != null)
                {
                   
                    canBus.ReceiveLoop(out rValue);
                  
                }
            });
           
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
                string valueHx = txtValue.Text;
                if (string.IsNullOrWhiteSpace(valueHx))
                {
                    MessageBox.Show($"Error: input value is Empty");
                    return;
                }
                byte[] data = ConvertStringToByte(txtValue.Text?.ToString());


                try
                {
                    var message = new Arinc825Message
                    {
                        Id = id,
                        Data = data
                    };
                    canBus.OpenChannel(0);

                    canBus.Send(message);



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
        public static byte[] ConvertStringToByte(string value)
        {
            string mes = value;
            string[] spArry = mes.Split(' ');
            int arryLengh = spArry.Length;
            byte[] convByte = new byte[arryLengh];
            int i = 0;
            foreach (var item in spArry)
            {
                convByte[i] = Convert.ToByte(item, 16);

                i++;
            }

            return convByte;

        }

    }

    public class CanBusHandler : ObservableObject
    {
        private string _detailsText;
        public string DetailsText
        {
            get => _detailsText;
            set => SetProperty(ref _detailsText, value);
        }
        private int handle;

        public void OpenChannel(int channel = 0)
        {
            Canlib.canInitializeLibrary();
            handle = Canlib.canOpenChannel(channel, Canlib.canOPEN_ACCEPT_VIRTUAL);
            Canlib.canSetBusParams(handle, Canlib.canBITRATE_500K, 0, 0, 0, 0);
            Canlib.canBusOn(handle);
        }

        public void Send(Arinc825Message msg)
        {
            Canlib.canWrite(handle, (int)msg.Id, msg.Data, msg.Dlc, Canlib.canMSG_EXT);
        }

        public void ReceiveLoop(out string result)
        {
            int id;
            byte[] data = new byte[8];
            int dlc, flags;
            long time;
            while (true)
            {

                var stat = Canlib.canRead(handle, out id, data, out dlc, out flags, out time);
                if (stat == Canlib.canStatus.canOK)
                {
                    StringBuilder sb = new StringBuilder();
                    var msg = new Arinc825Message { Id = (uint)id, Data = data.Take(dlc).ToArray() };
                    Console.WriteLine(msg);
                    sb.AppendLine($"接收的源数据：\r\n{msg}");
                    sb.AppendLine($"解析后的数据:\r\n{Arinc825Message.ParseId((uint)id).ToString()}");
                    sb.AppendLine($"DLC: {msg.Dlc}");
                    sb.AppendLine($"Data: {BitConverter.ToSingle(msg.Data, 0).ToString("F2")}");
                    result = sb.ToString();
                    DetailsText = result;
                }
                else
                {
                    result = string.Empty;
                }
            }
        }
    }
    public class Arinc825Message
    {
        public uint Id { get; set; }      // 29-bit CAN ID
        public byte[] Data { get; set; }  // 0~8 字节数据
        public byte Dlc => (byte)(Data?.Length ?? 0);

        // 构造 ID (设备类别 + 地址 + 消息类型 + 子类型)
        public static uint BuildId(byte deviceClass, byte sysAddr, byte msgType, byte subType)
        {
            return (uint)((deviceClass << 24) | (sysAddr << 16) | (msgType << 8) | subType);
        }

        // 解析 ID
        public static (byte deviceClass, byte sysAddr, byte msgType, byte subType) ParseId(uint id)
        {
            //byte deviceClass = (byte)((id >> 24) & 0x1F);
            //byte sysAddr = (byte)((id >> 16) & 0xFF);
            //byte msgType = (byte)((id >> 8) & 0xFF);
            //byte subType = (byte)(id & 0xFF);

            byte deviceClass = (byte)((id >> 21) & 0x1F);
            byte sysAddr = (byte)((id >> 13) & 0xFF);
            byte msgType = (byte)((id >> 5) & 0xFF);
            byte subType = (byte)(id & 0x1F);
            return (deviceClass, sysAddr, msgType, subType);
        }

        public override string ToString()
        {
            var (dc, sa, mt, st) = ParseId(Id);
            return $"[ARINC825] ID=0x{Id:X8} (DevClass={dc}, SysAddr={sa}, MsgType={mt}, SubType={st}), DLC={Dlc}, Data={BitConverter.ToString(Data)}";
        }
    }
     
}
