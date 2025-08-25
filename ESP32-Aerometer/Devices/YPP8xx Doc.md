# YPP8 系列—差压传感器

YPP8 的地址位信息如表所示，A1~7 为地址位，W/ R 为方向位。
7654321A | W/R
1101101 | 0/1

写寄存器的地址命令：0000000（0x00）
读寄存器的地址命令：0000001（0x01）


1. 读芯片所需配置的时序图:
Start -> SlaveAddr -> 1(read) -> Slave ACK -> Status -> Slave ACK -> MemData<15:8> -> Slave ACK -> MemData<7:0> -> N -> Stop

2. 读芯片压力和温度数据的时序图:
Start -> SlaveAddr -> 1(read) -> A -> Status ->  A -> SensorData<23:16> -> A -> SensorData<15:8> -> A -> SensorData<7:0> -> N -> Stop

I2C 通用寄存器

| 地址   | 描述         | RW  | Bit7            | Bit6 | Bit5 | Bit4 | Bit3 | Bit2                  | Bit1        | Bit0   | 默认值  |
| ---- | ---------- | --- | --------------- | ---- | ---- | ---- | ---- | --------------------- | ----------- | ------ | ---- |
| 0x06 | DATA_MSB   | R   | Data out<23:16> |      |      |      |      |                       |             |        | 0x00 |
| 0x07 | DATA_CSB   | R   | Data out<15:8>  |      |      |      |      |                       |             |        | 0x00 |
| 0x08 | DATA_LSB   | R   | Date out<7:0>   |      |      |      |      |                       |             |        | 0x00 |
| 0x09 | TEMP_MSB   | R   | Temp out<15:8>  |      |      |      |      |                       |             |        | 0x00 |
| 0x0A | TEMP_LSB   | R   | Temp out<7:0>   |      |      |      |      |                       |             |        | 0x00 |
| 0x30 | CMD        | RW  | Sleep_time<3:0> |      |      |      | Sco  | Measurement_ctrl<2:0> |             |        | 0x00 |
| 0x6C | OTP_CMD    | RW  | Blow start<6:0> |      |      |      |      |                       |             | margin | 0x00 |
| 0xA5 | Sys_config | RW  |                 |      |      |      |      |                       | Raw_data_on |        | OTP  |
|      |            |     |                 |      |      |      |      |                       |             |        |      |


### 压力寄存器 Reg0x06-Reg0x08:
Data_out:当‘ raw_data_on ’ = 0 时, 24 位 ADC 最低位的值等效于 (1/2^23)*(VEXT-PSW)。当‘ raw_data_on ’= 1 时，24 位ADC 储存较准后的值。将 raw_data_on 置 1，读取 24 位 ADC 储存较准后的值，ADC 数字到 Pa 转换（该转换过程与配置中的 FullScale 有关）：

YPP8 中 ADC 位为 24 位。数据格式：最高位为符号位（0 为正数，1 为负数），23 位数据位。23 位数据位中有高 N 位整数位，低 n 位
为小数位，则要求 n 满足不等式：2^(23-(n+1))<FullScale<2^(23-n)。其中 FullScale 单位为 Pa。确定小数位后，读取 ADC 数字转
换为 Pa 公式为：ADC 数值/2^n。

### 温度寄存器 Reg0x09-Reg0x0a
Temp_out:温度输出是一个二进制的 16 位的数 T，温度等于 T*(1/256)℃。


## YPP8 芯片读写操作
## （1）配置寄存器
a.启动 I2C；
b.发送写寄存器命令 0x00，等待回应；
c.向芯片写配置寄存器地址 0xA5，等待回应；
d.向芯片发送配置参数 0x00，0x11，等待回应；
e.关闭 I2C 通信，延时（≥5ms），芯片采集转换数据。
## （2）写读数据的地址，向芯片要数据
a.启动 I2C；
b.发送读寄存器命令 0x01,等待回应；
c.接收芯片输出数据状态，读取三个字节压力数据；
d.关闭 I2C 通信；
e.处理和上传数据。
温度数据的读写操作类似。
