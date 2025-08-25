using nanoFramework.UI;
using System;
using System.Runtime.InteropServices;

namespace GraphicDrivers
{
    /// <summary>
    /// ST7796U managed graphic driver. Modified from St7789
    /// </summary>
    public static class St7796U
    {
        private static GraphicDriver _driver;


        // Those enums are left like this to match the native side
        private enum ST7796U_CMD
        {
            NOP = 0x00,
            SOFTWARE_RESET = 0x01,
            Read_Display_ID = 0x04,
            Read_Number_of_the_Errors_on_DSI = 0x05,
            Read_Display_Status = 0x09,
            Read_Display_Power_Mode = 0x0A,
            Read_Display_MADCTL = 0x0B,
            Read_Display_Pixel_Format = 0x0C,
            Read_Display_Image_Mode = 0x0D,
            Read_Display_Signal_Mode = 0x0E,
            Read_Display_Self_Diagnostic_Result = 0x0F,
            Sleep_IN = 0x10,
            Sleep_OUT = 0x11,
            Partial_Display_Mode_On = 0x12,
            Normal_Display_Mode_On = 0x13,
            Display_Invertion_Off = 0x20,
            Display_Invertion_On = 0x21,
            Display_OFF = 0x28,
            Display_ON = 0x29,
            Column_Address_Set = 0x2A,
            Row_Address_Set = 0x2B,
            Memory_Write = 0x2C,
            Memory_Read = 0x2E,
            Partial_Area = 0x30,
            Vertical_Scrolling_Definition = 0x33,
            Tearing_Effect_Line_Off = 0x34,
            Tearing_Effect_Line_On = 0x35,
            Memory_Access_Control = 0x36,
            Vertical_Scroll_Start_Address_of_RAM = 0x37,
            Idle_Mode_Off = 0x38,
            Idle_Mode_On = 0x39,
            Interface_Pixel_Format_Set = 0x3A,
            Read_Memory_Continue = 0x3E,
            Write_Memory_Continue = 0x3C,
            Set_Tear_Scanline = 0x44,
            Get_Scanline = 0x45,
            Write_Display_Brightness = 0x51,
            Read_Display_Brightness_Value = 0x52,
            Write_CTRL_Display = 0x53,
            Read_CTRL_value_Display = 0x54,
            Write_Adaptive_Brightness_Control = 0x55,
            Read_Content_Adaptive_Brightness_Contro = 0x56,
            Read_ID1 = 0xDA,
            Read_ID2 = 0xDB,
            Read_ID3 = 0xDC,
            Read_ID4 = 0xD3,
            Interface_Mode_Control = 0xB0,
            Frame_Rate_Control = 0xB1, // In Normal Mode/Full Colors
            Frame_Rate_Control_2 = 0xB2, // In Idle Mode/8 colors
            Frame_Rate_Control_3 = 0xB3, // In Partial Mode/Full Color
            Display_Inversion_Control = 0xB4,
            Blanking_Porch_Control = 0xB5,
            Display_Function_Control = 0xB6,
            Entry_Mode_Set = 0xB7,
            Mode_Selection = 0xB9,
            Power_Control_1 = 0xC0,
            Power_Control_2 = 0xC1,
            Power_Control_3 = 0xC2,
            VCOM_Control = 0xC5,
            VCM_Offset = 0xC6,
            NVM_Address_Or_Data_Write = 0xD0,
            NVM_Byte_Program = 0xD0,
            NVM_Status_Read = 0xD2,
            Positive_Gamma_Control = 0xE0,
            Negative_Gamma_Control = 0xE1,
            Digital_Gamma_Control_1 = 0xE2,
            Digital_Gamma_Control_2 = 0xE3,
            Display_Output_Ctrl_Adjust = 0xE8,
            Command_Set_Control = 0xF0,
            SPI_Read_Control = 0xFB,
        };

        [Flags]
        private enum ST7796U_Orientation
        {
            MADCTL_MH = 0x04, // sets the Horizontal Refresh, 0=Left-Right and 1=Right-Left
            MADCTL_ML = 0x10, // sets the Vertical Refresh, 0=Top-Bottom and 1=Bottom-Top
            MADCTL_MV = 0x20, // sets the Row/Column Swap, 0=Normal and 1=Swapped
            MADCTL_MX = 0x40, // sets the Column Order, 0=Left-Right and 1=Right-Left
            MADCTL_MY = 0x80, // sets the Row Order, 0=Top-Bottom and 1=Bottom-Top

            MADCTL_BGR = 0x08 // Blue-Green-Red pixel order
        };


        /// <summary>
        /// Default weight. Use to overrride the one you'll pass in the screen and add it to the driver.
        /// </summary>
        public static ushort Width { get; } = 480;

        /// <summary>
        /// Default height. Use to overrride the one you'll pass in the screen and add it to the driver.
        /// </summary>
        public static ushort Height { get; } = 320;

        /// <summary>
        /// Gets the graphic driver for the ST7796U display.
        /// </summary>
        public static GraphicDriver GraphicDriver
        {
            get
            {
                if (_driver == null)
                {
                    _driver = new GraphicDriver()
                    {
                        MemoryWrite = (byte)ST7796U_CMD.Memory_Write,
                        SetColumnAddress = (byte)ST7796U_CMD.Column_Address_Set,
                        SetRowAddress = (byte)ST7796U_CMD.Row_Address_Set,

                        // From https://github.com/Bodmer/TFT_eSPI/blob/master/TFT_Drivers/ST7796_Init.h
                        InitializationSequence = new byte[] 
                        {
                            (byte)GraphicDriverCommandType.Sleep, 12, // Sleep for 120 ms
                            (byte)GraphicDriverCommandType.Command, 1, (byte)ST7796U_CMD.SOFTWARE_RESET,
                            (byte)GraphicDriverCommandType.Sleep, 12, // Sleep for 120 ms
                            (byte)GraphicDriverCommandType.Command, 1, (byte)ST7796U_CMD.Sleep_OUT,
                            (byte)GraphicDriverCommandType.Sleep, 12, // Sleep for 120 ms

                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Command_Set_Control, 0xC3, // Enable extension command 2 partI
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Command_Set_Control, 0x96, //Enable extension command 2 partII

                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Memory_Access_Control, (byte)(ST7796U_Orientation.MADCTL_ML | ST7796U_Orientation.MADCTL_BGR), // TODO: value may need to be adjusted

                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Interface_Pixel_Format_Set, 0x55, // Control interface color format set to 16
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Display_Inversion_Control, 0x01, // 1-dot inversion
                            (byte)GraphicDriverCommandType.Command, 4, (byte)ST7796U_CMD.Display_Function_Control, 0x80, 0x02, 0x3B,
                            (byte)GraphicDriverCommandType.Command, 9, (byte)ST7796U_CMD.Display_Output_Ctrl_Adjust, 0x40, 0x8A, 0x00, 0x00, 0x29, 0x19, 0xA5, 0x33,
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Power_Control_2, 0x06,
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Power_Control_3, 0xA7,
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.VCOM_Control, 0x18, // VCOM=0.9
                            (byte)GraphicDriverCommandType.Sleep, 12, // Sleep for 120 ms


                            (byte)GraphicDriverCommandType.Command, 15, (byte)ST7796U_CMD.Positive_Gamma_Control, 0xF0, 0x09, 0x0b, 0x06, 0x04, 0x15, 0x2F, 0x54, 0x42, 0x3C, 0x17, 0x14, 0x18, 0x1B,
                            (byte)GraphicDriverCommandType.Command, 15, (byte)ST7796U_CMD.Negative_Gamma_Control, 0xE0, 0x09, 0x0B, 0x06, 0x04, 0x03, 0x2B, 0x43, 0x42, 0x3B, 0x16, 0x14, 0x17, 0x1B,
                            (byte)GraphicDriverCommandType.Sleep, 12, // Sleep for 120 ms

                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Command_Set_Control, 0x3C, // Disable extension command 2 partI
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Command_Set_Control, 0x69, // Disable extension command 2 partII

                            (byte)GraphicDriverCommandType.Sleep, 12,
                            (byte)GraphicDriverCommandType.Command, 1, (byte)ST7796U_CMD.Display_ON,
                            // Sleep 50 ms
                            (byte)GraphicDriverCommandType.Sleep, 5,
                        },
                        OrientationLandscape = new byte[]
                        {
                            (byte)GraphicDriverCommandType.Command, 2, (byte)ST7796U_CMD.Memory_Access_Control, (byte)(ST7796U_Orientation.MADCTL_ML | ST7796U_Orientation.MADCTL_BGR),
                        },
                        PowerModeNormal = new byte[]
                        {
                            (byte)GraphicDriverCommandType.Command, 3, (byte)ST7796U_CMD.Sleep_IN, 0x00, 0x00,
                        },
                        PowerModeSleep = new byte[]
                        {
                            (byte)GraphicDriverCommandType.Command, 3, (byte)ST7796U_CMD.Sleep_IN, 0x00, 0x01,
                        },
                        DefaultOrientation = DisplayOrientation.Landscape,
                        Brightness = (byte)ST7796U_CMD.Write_Display_Brightness,
                        SetWindowType = SetWindowType.X8bitsY8Bits,
                        //SetWindowType = SetWindowType.X16bitsY16Bit,
                    };
                }


                return _driver;
            }
        }
    }
}