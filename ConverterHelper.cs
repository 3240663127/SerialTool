using HandyControl.Controls;
using System;
using System.Collections.Generic;
using System.Text;
namespace SerialTool
{
    class ConverterHelper
    {
        public static byte[] HexToBytes(string hexString)
        {
            try
            {
                string cleanHex = hexString.Replace(" ", "");

                byte[] bytes = new byte[cleanHex.Length / 2];

                for (int i = 0; i < bytes.Length; i++)
                {
                    string byteString = cleanHex.Substring(i * 2, 2);
                    bytes[i] = Convert.ToByte(byteString, 16);
                }
                return bytes;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"转换失败{ex.Message}");
                return [];
            }
        }

        public static string BytesToHex(byte[] bytes)
        {
            StringBuilder hexString = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
            {
                hexString.AppendFormat("{0:X2} ", b);
            }
            return hexString.ToString().TrimEnd();
        }

    }
}
