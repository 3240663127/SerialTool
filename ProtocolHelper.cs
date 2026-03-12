using System;
using System.Collections.Generic;
using System.Text;

namespace SerialTool
{
    public class ProtocolHelper
    {
        // 包头1 + 包头2 + 数据长度 + 操作 + 数据 + 校验码 + 包尾1 + 包尾2
        private static byte Head_1 = 0xAA;
        private static byte Head_2 = 0xBB;

        private static byte Tail_1 = 0xCC;
        private static byte Tail_2 = 0xDD;

        public static byte[] PackData(byte cmd, byte[] data)
        {
            var Pack = new List<byte>();
            Pack.Add(Head_1);
            Pack.Add(Head_2);
            Pack.Add((byte)(data.Length + 2));
            Pack.Add(cmd);
            Pack.AddRange(data);
            Pack.Add(XorVerify(cmd, data));
            Pack.Add(Tail_1);
            Pack.Add(Tail_2);
            return Pack.ToArray();
        }

        public static bool AnalysisPack(byte[] data,out byte cmd, out byte[] ResData)
        {
            cmd = 0;
            ResData = null;

            if (data == null || data.Length < 8) return false;

            int length = (int)data[2];

            if (length + 6 != data.Length) return false;

            if (data[0] != Head_1 || data[1] != Head_2 || data[length + 4] != Tail_1 || data[length + 5] != Tail_2) return false;

            cmd = data[3];

            ResData = new byte[length - 1];

            if(ResData.Length > 0)
            {
                Array.Copy(data, 4, ResData, 0, length - 1);
            }
            
            byte verifyCode = XorVerify(data[3], ResData);
            if (verifyCode != data[length + 3]) return false;

            return true;
        }

        private static byte XorVerify(byte cmd, byte[] data)
        {
            byte x = 0;
            x ^= cmd;
            foreach (byte b in data)
            {
                x ^= b;
            }
            return x;
        }
    }
}
