using System;
using System.Device.I2c;
using System.Threading;

namespace ESP32_Aerometer.Devices
{
    /// <summary>
    /// YPP8xx系列差压传感器驱动程序
    /// </summary>
    public class YPP8xx
    {
        private readonly I2cDevice _i2cDevice;
        private bool _isInitialized = false;

        // YPP8xx I2C地址 (7位地址格式)
        private const byte I2C_ADDRESS = 0b_1101_101; // 0x6D

        // 寄存器地址
        private enum YPP8xx_CMD : byte
        {
            WRITE_REGISTER = 0x00,
            READ_REGISTER = 0x01,

            DATA_MSB = 0x06,
            DATA_CSB = 0x07,
            DATA_LSB = 0x08,
            TEMP_MSB = 0x09,
            TEMP_LSB = 0x0A,

            CMD = 0x30,
            OTP_CMD = 0x6C,
            SYS_CONFIG = 0xA5,
        }

        /// <summary>
        /// 初始化YPP8xx传感器
        /// </summary>
        /// <param name="i2cBus">I2C总线编号</param>
        /// <param name="i2cAddress">I2C地址，默认为0x6D</param>
        public YPP8xx(int i2cBus, byte i2cAddress = I2C_ADDRESS)
        {
            var settings = new I2cConnectionSettings(i2cBus, i2cAddress);
            _i2cDevice = I2cDevice.Create(settings);
        }

        /// <summary>
        /// 初始化传感器配置
        /// </summary>
        public void Initialize()
        {
            if (!_isInitialized)
            {
                // 配置寄存器

                _i2cDevice.Write(new byte[] { (byte)(byte)YPP8xx_CMD.WRITE_REGISTER });

                _i2cDevice.Write(writeBuffer);




                // 配置寄存器
                byte[] writeBuffer = new byte[]
                {
                    (byte)YPP8xx_CMD.SYS_CONFIG,
                    0x00, 0x11
                };
                // 延时确保配置完成
                Thread.Sleep(10);

                _isInitialized = true;
            }
        }

        /// <summary>
        /// 读取压力数据
        /// </summary>
        /// <returns>压力值 (Pa)</returns>
        public double ReadPressure()
        {
            if (!_isInitialized)
                Initialize();

            // 发送读寄存器命令
            var result =  _i2cDevice.Write(new byte[] { (byte)YPP8xx_CMD.READ_REGISTER });
            
            // 读取状态和压力数据
            byte[] readBuffer = new byte[4]; // 状态 + 3字节压力数据
            _i2cDevice.Read(readBuffer);

            // 提取24位压力数据
            int pressureData = (readBuffer[1] << 16) | (readBuffer[2] << 8) | readBuffer[3];

            // 处理符号位（最高位）
            if ((pressureData & 0x800000) != 0)
            {
                // 负数处理
                pressureData = pressureData - 0x1000000;
            }

            // 转换为Pa (根据文档说明，需要根据FullScale和n值进行转换)
            // 这里假设FullScale为典型值，n=0，即直接返回原始值
            // 实际应用中需要根据具体传感器型号调整
            return pressureData;
        }

        /// <summary>
        /// 读取温度数据
        /// </summary>
        /// <returns>温度值 (°C)</returns>
        public double ReadTemperature()
        {
            if (!_isInitialized)
                Initialize();

            // 为了读取温度，我们需要定位到温度寄存器
            // 根据文档，我们需要重新发送读命令来获取温度数据
            _i2cDevice.Write(new byte[] { (byte)YPP8xx_CMD.READ_REGISTER });

            // 读取状态和传感器数据（包括温度）
            byte[] readBuffer = new byte[3]; // 状态 + 2字节温度数据
            _i2cDevice.Read(readBuffer);

            // 提取16位温度数据
            ushort temperatureData = (ushort)((readBuffer[2] << 8) | readBuffer[3]);

            // 转换为摄氏度 (T * 1/256)
            return temperatureData / 256.0;
        }

        /// <summary>
        /// 同时读取压力和温度数据
        /// </summary>
        /// <param name="pressure">压力值 (Pa)</param>
        /// <param name="temperature">温度值 (°C)</param>
        public void ReadPressureAndTemperature(out double pressure, out double temperature)
        {
            if (!_isInitialized)
                Initialize();

            // 发送读寄存器命令
            _i2cDevice.Write(new byte[] { (byte)YPP8xx_CMD.READ_REGISTER });

            // 读取所有数据: 状态 + 3字节压力 + 2字节温度
            byte[] readBuffer = new byte[6];
            _i2cDevice.Read(readBuffer);

            // 提取24位压力数据
            int pressureData = (readBuffer[1] << 16) | (readBuffer[2] << 8) | readBuffer[3];

            // 处理符号位（最高位）
            if ((pressureData & 0x800000) != 0)
            {
                // 负数处理
                pressureData = pressureData - 0x1000000;
            }

            // 提取16位温度数据
            ushort temperatureData = (ushort)((readBuffer[4] << 8) | readBuffer[5]);

            pressure = pressureData;
            temperature = temperatureData / 256.0;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            _i2cDevice?.Dispose();
        }
    }
}