using System;
using System.Collections.Generic;
using System.Text;

namespace SerialTool
{
    public class SerialPortConfig
    {
        public string PortName { get; set; } = "";
        public int BaudRate { get; set; }
        public int DataBits { get; set; }
        public string Parity { get; set; } = string.Empty;
        public double StopBits { get; set; }
        public string Handshake { get; set; } = "";
        public bool IsHexReceive { get; set; }
        public bool IsHexSend { get; set; }
        public bool ShowSend { get; set; }
        public bool ShowTime { get; set; }
        public bool ChangeLine { get; set; }
        public int Protocol { get; set; }
    }
}
